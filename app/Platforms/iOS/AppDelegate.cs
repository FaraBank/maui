using Foundation;

namespace FaraBank.NETClient.Application.Platforms.iOS;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
	protected override MauiApp CreateMauiApp() => FaraBankProgram.CreateMauiApp();
}