using Foundation;

namespace FaraBank.NETClient.Platforms.MacCatalyst;

[Register("AppDelegate")]
public class AppDelegate : MauiUIApplicationDelegate
{
	protected override MauiApp CreateMauiApp() => FaraBankProgram.CreateMauiApp();
}