using System.Text.Json;

namespace FaraBank.NETClient.Modules.Auth;

public class AuthService : IAuthContract
{
	public async Task<AuthStates> StateAsync(CancellationToken cancellationToken = default) {
		var tokensJson = await SecureStorage.Default.GetAsync("Tokens");
		if (string.IsNullOrWhiteSpace(tokensJson)) {
			return AuthStates.UnauthenticatedInstance;
		}

		var detailsJson = await SecureStorage.Default.GetAsync("Details");
		if (string.IsNullOrWhiteSpace(detailsJson)) {
			return AuthStates.UnauthenticatedInstance;
		}

		var authTokens = JsonSerializer.Deserialize<AuthTokens>(tokensJson) ?? throw new InvalidOperationException($"Unable to parse below json as AuthToken class: \n{tokensJson}");
		var userDetails = JsonSerializer.Deserialize<UserDetails>(detailsJson) ?? throw new InvalidOperationException($"Unable to parse below json as UserDetails class: \n{detailsJson}");

		return new AuthStates.Authenticated(authTokens, userDetails);
	}
}