using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Configs;
using FaraBank.NETClient.Core;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;

namespace FaraBank.NETClient.Modules.Auth;

public partial class AuthViewModel : ViewModelBase
{
	private readonly IAuthContract authProvider;

	private readonly AuthConfig authConfig;

	private readonly ApiConfig apiConfig;

	public AuthViewModel(IAuthContract authProvider, AuthConfig authConfig, ApiConfig apiConfig) {
		this.authProvider = authProvider;
		this.authConfig = authConfig;
		this.apiConfig = apiConfig;
		_ = InitializeAsync();
	}

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Loading))]
	[NotifyPropertyChangedFor(nameof(Unauthenticated))]
	[NotifyPropertyChangedFor(nameof(Authenticated))]
	[NotifyPropertyChangedFor(nameof(Title))]
	public partial AuthStates? State { get; set; }

	public string Title => State switch {
		null => "Loading",
		AuthStates.Unauthenticated => "Login",
		AuthStates.Authenticated => "Continue",
		_ => "Unknown",
	};

	public bool Loading => State is null;

	public bool Unauthenticated => State is AuthStates.Unauthenticated;

	public bool Authenticated => State is AuthStates.Authenticated;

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

	private async Task InitializeAsync() {
		State = await this.authProvider.StateAsync();
	}

	[RelayCommand]
	private async Task Login() {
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
			new Uri(authConfig.PostLoginRedirectUri)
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
		var userDetails = await client.ProfileAsync(apiConfig.ClientID);
		var userJson = System.Text.Json.JsonSerializer.Serialize(userDetails);
		await SecureStorage.Default.SetAsync(nameof(SecureStorageKeys.Details), userJson);

		await InitializeAsync();
	}

	[RelayCommand]
	private async Task Logout() {
		await authProvider.LogoutAsync();
		await InitializeAsync();
	}
}