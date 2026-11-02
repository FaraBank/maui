using FaraBank.NETClient.Application.Core;
using FaraBank.NETClient.Library.Modules;
using System.Text.Json;

namespace FaraBank.NETClient.Application.Modules.Authenticate;

public class AuthHandler : DelegatingHandler
{
	protected override async Task<HttpResponseMessage> SendAsync(
		HttpRequestMessage request,
		CancellationToken cancellationToken
	) {
		var tokensJson = (await SecureStorage.Default.GetAsync(nameof(SecureStorageKeys.Tokens))) ?? throw new InvalidOperationException();
		var tokensObj = JsonSerializer.Deserialize<StoredTokens>(tokensJson) ?? throw new InvalidOperationException();

		if (!string.IsNullOrWhiteSpace(tokensObj.IssuedTokens.AccessToken)) {
			request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokensObj.IssuedTokens.AccessToken);
		}

		return await base.SendAsync(request, cancellationToken);
	}
}