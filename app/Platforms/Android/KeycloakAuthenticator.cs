using Android.Content;
using AndroidX.Browser.CustomTabs;

namespace FaraBank.NETClient.Application.Platforms.Android;

internal static class KeycloakAuthenticator
{
	private static TaskCompletionSource<WebAuthenticatorResult>? pending;

	public static Task<WebAuthenticatorResult> AuthenticateAsync(Uri url, CancellationToken cancellationToken) {
		var activity = Platform.CurrentActivity ?? throw new InvalidOperationException("No current activity.");
		var result = new TaskCompletionSource<WebAuthenticatorResult>(TaskCreationOptions.RunContinuationsAsynchronously);
		pending = result;
		cancellationToken.Register(() => result.TrySetCanceled(cancellationToken));

		var tabs = new CustomTabsIntent.Builder().Build();
		tabs.Intent.AddFlags(ActivityFlags.NoHistory);
		tabs.Intent.AddFlags(ActivityFlags.ExcludeFromRecents);
		var parsedUrl = global::Android.Net.Uri.Parse(url.ToString()) ?? throw new InvalidOperationException("Authentication url is invalid.");
		tabs.LaunchUrl(activity, parsedUrl);
		return result.Task;
	}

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