using Android.App;
using Android.Runtime;

namespace FaraBank.NETClient.Platforms.Android;

[Application]
public class MainApplication(IntPtr handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership)
{
	protected override MauiApp CreateMauiApp() => FaraBankProgram.CreateMauiApp();
}