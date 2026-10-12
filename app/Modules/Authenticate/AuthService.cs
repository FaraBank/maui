using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Configs;
using FaraBank.NETClient.Core;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FaraBank.NETClient.Modules.Authenticate;

public class AuthService(AuthConfig authConfig, ApiConfig apiConfig) : IAuthContract, IDisposable
{
	private static readonly TimeSpan AccessTokenRefreshSkew = TimeSpan.FromSeconds(60);

	private readonly SemaphoreSlim refreshLock = new(1, 1);

	private bool disposed;

	public StoredTokens? StoredToken { get; private set; }

	public LoggedInUser? UserDetails { get; private set; }

	async Task<AuthStates> IAuthContract.StateAsync(CancellationToken cancellationToken) {
		var tokensJson = await SecureStorage.Default.GetAsync(nameof(SecureStorageKeys.Tokens));
		if (string.IsNullOrWhiteSpace(tokensJson)) {
			ClearTokensCache();
			return AuthStates.UnauthenticatedInstance;
		}

		var detailsJson = await SecureStorage.Default.GetAsync(nameof(SecureStorageKeys.Details));
		if (string.IsNullOrWhiteSpace(detailsJson)) {
			ClearTokensCache();
			return AuthStates.UnauthenticatedInstance;
		}

		var options = new JsonSerializerOptions {
			UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
		};

		this.StoredToken = JsonSerializer.Deserialize<StoredTokens>(tokensJson, options) ?? throw new InvalidOperationException($"Unable to parse below json as {nameof(StoredToken)} class: \n{tokensJson}");
		this.UserDetails = JsonSerializer.Deserialize<LoggedInUser>(detailsJson, options) ?? throw new InvalidOperationException($"Unable to parse below json as {nameof(UserDetails)} class: \n{detailsJson}");

		if (IsJwtExpired(this.StoredToken.RefreshTokenExpiration, TimeSpan.Zero)) {
			ClearTokensCache();
			return AuthStates.UnauthenticatedInstance;
		}

		return new AuthStates.Authenticated(StoredToken!, UserDetails!);
	}

	async Task IAuthContract.LogoutAsync(CancellationToken cancellationToken) {
		var tokensJson = await SecureStorage.Default.GetAsync(nameof(SecureStorageKeys.Tokens));
		if (string.IsNullOrWhiteSpace(tokensJson)) {
			this.DeleteTokens();
			return;
		}

		var authTokens = JsonSerializer.Deserialize<StoredTokens>(tokensJson);
		if (authTokens == null) {
			this.DeleteTokens();
			return;
		}

		var logoutUrl =
			$"{authConfig.RealmUrl}/protocol/openid-connect/logout" +
			$"?client_id={Uri.EscapeDataString(authConfig.ClientID)}" +
			$"&id_token_hint={Uri.EscapeDataString(authTokens.IssuedTokens.IdToken)}" +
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
		if (this.StoredToken is null) {
			await this.RedirectToLoginAsync();
			throw new InvalidOperationException("User is not authenticated.");
		}

		if (!await this.TryRefreshAsync(rejectedAccessToken: null, cancellationToken)) {
			await this.RedirectToLoginAsync();
			throw new InvalidOperationException("Authentication token could not be refreshed.");
		}

		var accessToken = this.StoredToken?.IssuedTokens.AccessToken ?? throw new InvalidOperationException("User is not authenticated.");
		try {
			return await action(cancellationToken);
		} catch (ApiException exception) when (exception.StatusCode == (int)HttpStatusCode.Unauthorized) {
			if (!await this.TryRefreshAsync(rejectedAccessToken: accessToken, cancellationToken)) {
				await this.RedirectToLoginAsync();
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

	private static bool IsJwtExpired(long expiration, TimeSpan skew) {
		var expiresAt = DateTimeOffset.FromUnixTimeSeconds(expiration);
		return expiresAt <= DateTimeOffset.UtcNow.Add(skew);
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

	private static bool IsUrl(string value) => Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

	private void ClearTokensCache() {
		this.StoredToken = null;
		this.UserDetails = null;
	}

	private async Task<bool> TryRefreshAsync(string? rejectedAccessToken, CancellationToken cancellationToken = default) {
		await this.refreshLock.WaitAsync(cancellationToken);
		try {
			var tokens = this.StoredToken;
			if (tokens is null) {
				return false;
			}

			var refreshRequired = rejectedAccessToken is null
				? IsJwtExpired(tokens.AccessTokenExpiration, AccessTokenRefreshSkew)
				: tokens.IssuedTokens.AccessToken == rejectedAccessToken;
			if (!refreshRequired) {
				return true;
			}

			if (string.IsNullOrWhiteSpace(tokens.IssuedTokens.RefreshToken) || IsJwtExpired(tokens.RefreshTokenExpiration, TimeSpan.Zero)) {
				return false;
			}

			using var http = new HttpClient();
			using var response = await http.PostAsync(
				$"{authConfig.RealmUrl}/protocol/openid-connect/token",
				new FormUrlEncodedContent(new Dictionary<string, string> {
					["grant_type"] = "refresh_token",
					["client_id"] = authConfig.ClientID,
					["refresh_token"] = tokens.IssuedTokens.RefreshToken,
				}),
				cancellationToken);

			if (!response.IsSuccessStatusCode) {
				return false;
			}

			IssuedTokens? refreshed;
			try {
				refreshed = JsonSerializer.Deserialize<IssuedTokens>(await response.Content.ReadAsStringAsync(cancellationToken));
			} catch (JsonException) {
				return false;
			}

			if (refreshed is null || string.IsNullOrWhiteSpace(refreshed.AccessToken)) {
				return false;
			}

			if (string.IsNullOrWhiteSpace(refreshed.RefreshToken)) {
				refreshed = refreshed with { RefreshToken = tokens.IssuedTokens.RefreshToken };
			}

			if (string.IsNullOrWhiteSpace(refreshed.IdToken)) {
				refreshed = refreshed with { IdToken = tokens.IssuedTokens.IdToken };
			}

			this.StoredToken = StoredTokens.From(refreshed);
			await SecureStorage.Default.SetAsync(nameof(SecureStorageKeys.Tokens), JsonSerializer.Serialize(StoredToken));
			return true;
		} finally {
			this.refreshLock.Release();
		}
	}

	private async Task RedirectToLoginAsync() {
		this.DeleteTokens();
		if (Shell.Current is null) {
			return;
		}

		await MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync("///auth"));
	}

	private void DeleteTokens() {
		ClearTokensCache();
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
#if ANDROID
		var result = await Platforms.Android.KeycloakAuthenticator.AuthenticateAsync(new Uri(authorizationUrl), cancellationToken);
#else
		var result = await WebAuthenticator.Default.AuthenticateAsync(
			new Uri(authorizationUrl),
			new Uri(authConfig.PostLoginRedirectUri),
			cancellationToken: cancellationToken
			);
#endif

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
			}),
			cancellationToken
		);

		tokenResponse.EnsureSuccessStatusCode();

		var tokenJson = await tokenResponse.Content.ReadAsStringAsync(cancellationToken);

		var authTokens = System.Text.Json.JsonSerializer.Deserialize<IssuedTokens>(tokenJson) ?? throw new InvalidOperationException();
		this.StoredToken = StoredTokens.From(authTokens);

		tokenJson = System.Text.Json.JsonSerializer.Serialize(StoredToken);
		await SecureStorage.Default.SetAsync(nameof(SecureStorageKeys.Tokens), tokenJson);

		var client = new Client(apiConfig.BaseUrl, http);
		http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authTokens.AccessToken);
		var userDetails = await client.ProfileAsync(apiConfig.ClientID, cancellationToken);
		var userJson = System.Text.Json.JsonSerializer.Serialize(userDetails);
		await SecureStorage.Default.SetAsync(nameof(SecureStorageKeys.Details), userJson);
	}
}