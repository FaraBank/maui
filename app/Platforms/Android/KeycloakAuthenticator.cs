namespace FaraBank.NETClient.Application.Platforms.Android;

internal static class KeycloakAuthenticator
{
	private static TaskCompletionSource<WebAuthenticatorResult>? pending;

	public static bool TryComplete(string callbackUri) {
		var result = pending;
		pending = null;
		if (result is null || result.Task.IsCompleted) {
			return false;
		}

		result.TrySetResult(new WebAuthenticatorResult(new Uri(callbackUri)));
		return true;
	}
}