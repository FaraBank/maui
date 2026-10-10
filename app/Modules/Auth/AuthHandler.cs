using FaraBank.NETClient.Core;
using System.Text.Json;

namespace FaraBank.NETClient.Modules.Auth;

public class AuthHandler : DelegatingHandler
{
	protected override async Task<HttpResponseMessage> SendAsync(
		HttpRequestMessage request,
		CancellationToken cancellationToken
	) {
		var tokensJson = (await SecureStorage.Default.GetAsync(SecureStorageKeys.Tokens.ToString())) ?? throw new InvalidOperationException();
		var tokensObj = JsonSerializer.Deserialize<AuthTokens>(tokensJson) ?? throw new InvalidOperationException();

		if (!string.IsNullOrWhiteSpace(tokensObj.AccessToken)) {
			request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokensObj.AccessToken);
		}

		return await base.SendAsync(request, cancellationToken);
	}
}