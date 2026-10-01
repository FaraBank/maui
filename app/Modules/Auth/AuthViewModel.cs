using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaraBank.NETClient.Core;
using System.Security.Cryptography;
using System.Text;

namespace FaraBank.NETClient.Modules.Auth;

public partial class AuthViewModel : ViewModelBase
{
	private readonly IAuthContract authProvider;

	private readonly AuthOptions options;

	[ObservableProperty]
	private AuthStates? state;

	public AuthViewModel(IAuthContract authProvider, AuthOptions options) {
		this.authProvider = authProvider;
		this.options = options;
		_ = InitializeAsync();
	}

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

	private async Task InitializeAsync() {
		State = await this.authProvider.StateAsync();
	}

	[RelayCommand]
	private async Task Login() {
		// 1. Generate PKCE values
		var (codeVerifier, codeChallenge) = GeneratePkceCodeChallenge();

		// 2. Build authorization URL
		var authorizationUrl =
			$"{options.BaseUrl}/protocol/openid-connect/auth" +
			$"?client_id={Uri.EscapeDataString(options.ClientId)}" +
			"&response_type=code" +
			$"&redirect_uri={Uri.EscapeDataString(options.RedirectUri)}" +
			$"&scope={Uri.EscapeDataString(options.Scopes)}" +
			$"&code_challenge={Uri.EscapeDataString(codeChallenge)}" +
			"&code_challenge_method=S256";

		// 3. Open browser and wait for redirect
		var result = await WebAuthenticator.Default.AuthenticateAsync(
			new Uri(authorizationUrl),
			new Uri(options.RedirectUri)
		);

		// 4. Get authorization code from redirect
		if (!result.Properties.TryGetValue("code", out var code)) {
			throw new InvalidOperationException("Authorization code was not returned.");
		}

		// 5. Exchange code + PKCE verifier for tokens
		using var http = new HttpClient();

		var tokenUrl =
			$"{options.BaseUrl}/protocol/openid-connect/token";

		var tokenResponse = await http.PostAsync(
			tokenUrl,
			new FormUrlEncodedContent(new Dictionary<string, string>
			{
				["grant_type"] = "authorization_code",
				["client_id"] = options.ClientId,
				["code"] = code,
				["redirect_uri"] = options.RedirectUri,
				["code_verifier"] = codeVerifier,
			}));

		tokenResponse.EnsureSuccessStatusCode();

		var tokenJson = await tokenResponse.Content.ReadAsStringAsync();

		var authTokens = System.Text.Json.JsonSerializer.Deserialize<AuthTokens>(tokenJson);
		await SecureStorage.Default.SetAsync(nameof(SecureStorageKeys.Tokens), tokenJson);

		Console.WriteLine(authTokens);
	}
}