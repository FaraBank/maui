using Android.App;
using Android.Content.PM;
using Android.OS;

namespace FaraBank.NETClient.Application.Platforms.Android;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
	protected override void OnCreate(Bundle? savedInstanceState) {
		UiTesting.UiTestSession.Apply(Intent?.GetStringExtra("uiTest"));
		base.OnCreate(savedInstanceState);
	}
}