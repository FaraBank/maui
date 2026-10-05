using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Configs;
using FaraBank.NETClient.Core;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace FaraBank.NETClient.Modules.Auth;

public class AuthService(AuthConfig authConfig, ApiConfig apiConfig) : IAuthContract
{
	async Task<AuthStates> IAuthContract.StateAsync(CancellationToken cancellationToken) {
		var tokensJson = await SecureStorage.Default.GetAsync(nameof(SecureStorageKeys.Tokens));
		if (string.IsNullOrWhiteSpace(tokensJson)) {
			return AuthStates.UnauthenticatedInstance;
		}

		var detailsJson = await SecureStorage.Default.GetAsync(nameof(SecureStorageKeys.Details));
		if (string.IsNullOrWhiteSpace(detailsJson)) {
			return AuthStates.UnauthenticatedInstance;
		}

		var authTokens = JsonSerializer.Deserialize<AuthTokens>(tokensJson) ?? throw new InvalidOperationException($"Unable to parse below json as AuthToken class: \n{tokensJson}");
		var userDetails = JsonSerializer.Deserialize<UserDetails>(detailsJson) ?? throw new InvalidOperationException($"Unable to parse below json as UserDetails class: \n{detailsJson}");

		return new AuthStates.Authenticated(authTokens, userDetails);
	}

	async Task IAuthContract.LogoutAsync(CancellationToken cancellationToken) {
		var tokensJson = await SecureStorage.Default.GetAsync(nameof(SecureStorageKeys.Tokens));
		if (string.IsNullOrWhiteSpace(tokensJson)) {
			return;
		}

		var authTokens = JsonSerializer.Deserialize<AuthTokens>(tokensJson);
		if (authTokens == null) {
			return;
		}

		var logoutUrl =
			$"{authConfig.RealmUrl}/protocol/openid-connect/logout" +
			$"?client_id={Uri.EscapeDataString(authConfig.ClientID)}" +
			$"&id_token_hint={Uri.EscapeDataString(authTokens.IdToken)}" +
			$"&post_logout_redirect_uri={Uri.EscapeDataString(authConfig.PostLogoutRedirectUri)}";

		await Launcher.Default.OpenAsync(logoutUrl);

		// Logout completed
		SecureStorage.Default.Remove(nameof(SecureStorageKeys.Tokens));
		SecureStorage.Default.Remove(nameof(SecureStorageKeys.Details));
	}

	async Task IAuthContract.LoginAsync(CancellationToken cancellationToken) {
		try {
			await LoginInternalAsync(cancellationToken);
		} catch (TaskCanceledException e) {
			Console.WriteLine(e);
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

	private static bool IsUrl(string value) => Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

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