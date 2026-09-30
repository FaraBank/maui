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
		(_, string codeChallenge) = GeneratePkceCodeChallenge();

		var authorizationUrl =
			$"{options.BaseUrl}/protocol/openid-connect/auth" +
			$"?client_id={Uri.EscapeDataString(options.ClientId)}" +
			"&response_type=code" +
			$"&redirect_uri={Uri.EscapeDataString(options.RedirectUri)}" +
			$"&scope={Uri.EscapeDataString(options.Scopes)}" +
			$"&code_challenge={Uri.EscapeDataString(codeChallenge)}" +
			"&code_challenge_method=S256";

		await WebAuthenticator.Default.AuthenticateAsync(
			new Uri(authorizationUrl),
			new Uri(options.RedirectUri)
		);
	}
}