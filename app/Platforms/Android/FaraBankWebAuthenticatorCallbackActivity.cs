using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace FaraBank.NETClient.Platforms.Android;

[Activity(NoHistory = true, LaunchMode = LaunchMode.SingleTop, Exported = true)]
[IntentFilter([Intent.ActionView,], Categories = [Intent.CategoryDefault, Intent.CategoryBrowsable,], DataScheme = "farabank")]
public class FaraBankWebAuthenticatorCallbackActivity : WebAuthenticatorCallbackActivity
{
	protected override void OnCreate(Bundle? savedInstanceState) {
		var callbackUri = Intent?.DataString;
		if (callbackUri is not null && KeycloakAuthenticator.TryComplete(callbackUri)) {
			Finish();
			return;
		}

		base.OnCreate(savedInstanceState);
	}
}