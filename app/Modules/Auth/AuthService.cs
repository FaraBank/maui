using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Configs;
using FaraBank.NETClient.Core;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace FaraBank.NETClient.Modules.Auth;

public class AuthService(AuthConfig authConfig, ApiConfig apiConfig) : IAuthContract, IDisposable
{
	private static readonly TimeSpan AccessTokenRefreshSkew = TimeSpan.FromSeconds(60);

	private readonly SemaphoreSlim refreshLock = new(1, 1);

	private bool disposed;

	public AuthTokens? AuthTokens { get; private set; }

	public UserDetails? UserDetails { get; private set; }

	async Task<AuthStates> IAuthContract.StateAsync(CancellationToken cancellationToken) {
		var tokensJson = await SecureStorage.Default.GetAsync(nameof(SecureStorageKeys.Tokens));
		if (string.IsNullOrWhiteSpace(tokensJson)) {
			this.AuthTokens = null;
			this.UserDetails = null;
			return AuthStates.UnauthenticatedInstance;
		}

		var detailsJson = await SecureStorage.Default.GetAsync(nameof(SecureStorageKeys.Details));
		if (string.IsNullOrWhiteSpace(detailsJson)) {
			this.AuthTokens = null;
			this.UserDetails = null;
			return AuthStates.UnauthenticatedInstance;
		}

		this.AuthTokens = JsonSerializer.Deserialize<AuthTokens>(tokensJson) ?? throw new InvalidOperationException($"Unable to parse below json as AuthToken class: \n{tokensJson}");
		this.UserDetails = JsonSerializer.Deserialize<UserDetails>(detailsJson) ?? throw new InvalidOperationException($"Unable to parse below json as UserDetails class: \n{detailsJson}");

		return new AuthStates.Authenticated(AuthTokens!, UserDetails!);
	}

	async Task IAuthContract.LogoutAsync(CancellationToken cancellationToken) {
		var tokensJson = await SecureStorage.Default.GetAsync(nameof(SecureStorageKeys.Tokens));
		if (string.IsNullOrWhiteSpace(tokensJson)) {
			this.DeleteTokens();
			return;
		}

		var authTokens = JsonSerializer.Deserialize<AuthTokens>(tokensJson);
		if (authTokens == null) {
			this.DeleteTokens();
			return;
		}

		var logoutUrl =
			$"{authConfig.RealmUrl}/protocol/openid-connect/logout" +
			$"?client_id={Uri.EscapeDataString(authConfig.ClientID)}" +
			$"&id_token_hint={Uri.EscapeDataString(authTokens.IdToken)}" +
			$"&post_logout_redirect_uri={Uri.EscapeDataString(authConfig.PostLogoutRedirectUri)}";

		await Launcher.Default.OpenAsync(logoutUrl);

		// Logout completed
		this.DeleteTokens();
	}

	async Task IAuthContract.LoginAsync(CancellationToken cancellationToken) {
		try {
			await LoginInternalAsync(cancellationToken);
		} catch (TaskCanceledException e) {
			Console.WriteLine(e);
		}
	}

	async Task<T> IAuthContract.Call<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken) {
		if (this.AuthTokens is null) {
			throw new InvalidOperationException("User is not authenticated.");
		}

		if (!await this.TryRefreshAsync(cancellationToken, rejectedAccessToken: null)) {
			this.DeleteTokens();
			throw new InvalidOperationException("Authentication token could not be refreshed.");
		}

		var accessToken = this.AuthTokens?.AccessToken ?? throw new InvalidOperationException("User is not authenticated.");
		try {
			return await action(cancellationToken);
		} catch (ApiException exception) when (exception.StatusCode == (int)HttpStatusCode.Unauthorized) {
			if (!await this.TryRefreshAsync(cancellationToken, rejectedAccessToken: accessToken)) {
				this.DeleteTokens();
				throw;
			}

			return await action(cancellationToken);
		}
	}

	public void Dispose() {
		this.Dispose(true);
		GC.SuppressFinalize(this);
	}

	protected virtual void Dispose(bool disposing) {
		if (this.disposed) {
			return;
		}

		if (disposing) {
			this.refreshLock.Dispose();
		}

		this.disposed = true;
	}

	private static bool IsJwtExpired(string jwt, TimeSpan skew) {
		if (!TryGetJwtExpiry(jwt, out var expiresAt)) {
			return false;
		}

		return expiresAt <= DateTimeOffset.UtcNow.Add(skew);
	}

	private static bool TryGetJwtExpiry(string jwt, out DateTimeOffset expiresAt) {
		expiresAt = default;
		if (string.IsNullOrWhiteSpace(jwt)) {
			return false;
		}

		var parts = jwt.Split('.');
		if (parts.Length < 2) {
			return false;
		}

		try {
			var json = Encoding.UTF8.GetString(Base64UrlDecode(parts[1]));
			using var document = JsonDocument.Parse(json);
			if (!document.RootElement.TryGetProperty("exp", out var exp) || !exp.TryGetInt64(out var seconds)) {
				return false;
			}

			expiresAt = DateTimeOffset.FromUnixTimeSeconds(seconds);
			return true;
		} catch (FormatException) {
			return false;
		} catch (JsonException) {
			return false;
		} catch (ArgumentException) {
			return false;
		}
	}

	private static (string Verifier, string Challenge) GeneratePkceCodeChallenge() {
		var bytes = RandomNumberGenerator.GetBytes(32);
		var verifier = Base64UrlEncode(bytes);
		var hash = SHA256.HashData(Encoding.ASCII.GetBytes(verifier));
		var challenge = Base64UrlEncode(hash);
		return (verifier, challenge);
	}

	private static string Base64UrlEncode(byte[] bytes) {
		return Convert.ToBase64String(bytes)
			.TrimEnd('=')
			.Replace('+', '-')
			.Replace('/', '_');
	}

	private static byte[] Base64UrlDecode(string value) {
		var padded = value.Replace('-', '+').Replace('_', '/');
		var remainder = padded.Length % 4;
		if (remainder > 0) {
			padded = padded.PadRight(padded.Length + (4 - remainder), '=');
		}

		return Convert.FromBase64String(padded);
	}

	private static bool IsUrl(string value) => Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

	private async Task<bool> TryRefreshAsync(CancellationToken cancellationToken, string? rejectedAccessToken) {
		await this.refreshLock.WaitAsync(cancellationToken);
		try {
			var tokens = this.AuthTokens;
			if (tokens is null) {
				return false;
			}

			var refreshRequired = rejectedAccessToken is null
				? IsJwtExpired(tokens.AccessToken, AccessTokenRefreshSkew)
				: tokens.AccessToken == rejectedAccessToken;
			if (!refreshRequired) {
				return true;
			}

			if (string.IsNullOrWhiteSpace(tokens.RefreshToken) || IsJwtExpired(tokens.RefreshToken, TimeSpan.Zero)) {
				return false;
			}

			using var http = new HttpClient();
			using var response = await http.PostAsync(
				$"{authConfig.RealmUrl}/protocol/openid-connect/token",
				new FormUrlEncodedContent(new Dictionary<string, string> {
					["grant_type"] = "refresh_token",
					["client_id"] = authConfig.ClientID,
					["refresh_token"] = tokens.RefreshToken,
				}),
				cancellationToken);

			if (!response.IsSuccessStatusCode) {
				return false;
			}

			AuthTokens? refreshed;
			try {
				refreshed = JsonSerializer.Deserialize<AuthTokens>(await response.Content.ReadAsStringAsync(cancellationToken));
			} catch (JsonException) {
				return false;
			}

			if (refreshed is null || string.IsNullOrWhiteSpace(refreshed.AccessToken)) {
				return false;
			}

			if (string.IsNullOrWhiteSpace(refreshed.RefreshToken)) {
				refreshed = refreshed with { RefreshToken = tokens.RefreshToken };
			}

			if (string.IsNullOrWhiteSpace(refreshed.IdToken)) {
				refreshed = refreshed with { IdToken = tokens.IdToken };
			}

			this.AuthTokens = refreshed;
			await SecureStorage.Default.SetAsync(nameof(SecureStorageKeys.Tokens), JsonSerializer.Serialize(refreshed));
			return true;
		} finally {
			this.refreshLock.Release();
		}
	}

	private void DeleteTokens() {
		this.AuthTokens = null;
		this.UserDetails = null;
		SecureStorage.Default.Remove(nameof(SecureStorageKeys.Tokens));
		SecureStorage.Default.Remove(nameof(SecureStorageKeys.Details));
	}

	private async Task LoginInternalAsync(CancellationToken cancellationToken) {
		// 1. Generate PKCE values
		var (codeVerifier, codeChallenge) = GeneratePkceCodeChallenge();

		if (!IsUrl(authConfig.RealmUrl)) {
			throw new InvalidOperationException($"value `{authConfig.RealmUrl}` is not valid url. Define it by env variable Auth__BaseUrl.");
		}

		// 2. Build authorization URL
		var authorizationUrl =
			$"{authConfig.RealmUrl}/protocol/openid-connect/auth" +
			$"?client_id={Uri.EscapeDataString(authConfig.ClientID)}" +
			"&response_type=code" +
			$"&redirect_uri={Uri.EscapeDataString(authConfig.PostLoginRedirectUri)}" +
			$"&scope={Uri.EscapeDataString(authConfig.Scopes)}" +
			$"&code_challenge={Uri.EscapeDataString(codeChallenge)}" +
			"&code_challenge_method=S256";

		await Console.Error.WriteLineAsync("--------------------------------Starting authentication...");

		// 3. Open browser and wait for redirect
		var result = await WebAuthenticator.Default.AuthenticateAsync(
			new Uri(authorizationUrl),
			new Uri(authConfig.PostLoginRedirectUri),
			cancellationToken: cancellationToken
			);

		await Console.Error.WriteLineAsync("--------------------------------Authentication returned!");

		// 4. Get authorization code from redirect
		if (!result.Properties.TryGetValue("code", out var code)) {
			throw new InvalidOperationException("Authorization code was not returned.");
		}

		// 5. Exchange code + PKCE verifier for tokens
		using var http = new HttpClient();

		var tokenUrl = $"{authConfig.RealmUrl}/protocol/openid-connect/token";

		var tokenResponse = await http.PostAsync(
			tokenUrl,
			new FormUrlEncodedContent(new Dictionary<string, string> {
				["grant_type"] = "authorization_code",
				["client_id"] = authConfig.ClientID,
				["code"] = code,
				["redirect_uri"] = authConfig.PostLoginRedirectUri,
				["code_verifier"] = codeVerifier,
			}));

		await Console.Error.WriteLineAsync("--------------------------------Token returned!");

		tokenResponse.EnsureSuccessStatusCode();

		await Console.Error.WriteLineAsync("--------------------------------Token is OK!");

		var tokenJson = await tokenResponse.Content.ReadAsStringAsync();

		await Console.Error.WriteLineAsync("--------------------------------Token is JSON!");

		var authTokens = System.Text.Json.JsonSerializer.Deserialize<AuthTokens>(tokenJson) ?? throw new InvalidOperationException();
		this.AuthTokens = authTokens;
		await Console.Error.WriteLineAsync("--------------------------------Token is AuthTokens!");

		tokenJson = System.Text.Json.JsonSerializer.Serialize(authTokens);
		await SecureStorage.Default.SetAsync(nameof(SecureStorageKeys.Tokens), tokenJson);

		var client = new Client(apiConfig.BaseUrl, http);
		http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authTokens.AccessToken);
		var userDetails = await client.ProfileAsync(apiConfig.ClientID, cancellationToken);
		var userJson = System.Text.Json.JsonSerializer.Serialize(userDetails);
		await SecureStorage.Default.SetAsync(nameof(SecureStorageKeys.Details), userJson);
	}
}