using System.Text.Json;

namespace FaraBank.NETClient.Library.Modules.Authenticate;

internal static class AuthTokenRefresh
{
	internal static async Task<IssuedTokens?> RequestAsync(HttpClient http, string realmUrl, string clientId, string refreshToken, CancellationToken cancellationToken) {
		using var response = await http.PostAsync(
			$"{realmUrl}/protocol/openid-connect/token",
			new FormUrlEncodedContent(new Dictionary<string, string> {
				["grant_type"] = "refresh_token",
				["client_id"] = clientId,
				["refresh_token"] = refreshToken,
			}),
			cancellationToken);
		if (!response.IsSuccessStatusCode) {
			return null;
		}

		try {
			return JsonSerializer.Deserialize<IssuedTokens>(await response.Content.ReadAsStringAsync(cancellationToken));
		} catch (JsonException) {
			return null;
		}
	}
}