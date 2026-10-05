using FaraBank.NETClient.Core;
using System.Text.Json;

namespace FaraBank.NETClient.Modules.Auth;

public class AuthService(AuthConfig authConfig) : IAuthContract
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
}