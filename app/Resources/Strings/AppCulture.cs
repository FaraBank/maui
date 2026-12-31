using FaraBank.NETClient.Library.Configs;
using System.Globalization;

namespace FaraBank.NETClient.Application.Resources.Strings;

public static class AppCulture
{
	private const string LanguageKey = "APP_LANGUAGE";

#if WINDOWS
	private static readonly string StartupLanguage = CultureInfo.CurrentUICulture.Name;
#endif

	public static AppLanguage Current { get; private set; } = AppLanguage.English;

	public static void Apply() {
		Current = Chosen() ?? AppLanguage.FromTag(DeviceLanguage()) ?? AppLanguage.English;
		var culture = CultureInfo.GetCultureInfo(Current.Code);
		CultureInfo.DefaultThreadCurrentCulture = culture;
		CultureInfo.DefaultThreadCurrentUICulture = culture;
		CultureInfo.CurrentCulture = culture;
		CultureInfo.CurrentUICulture = culture;
#if IOS || MACCATALYST
		// Navigation bars and other native views follow the device language unless told otherwise.
		var direction = culture.TextInfo.IsRightToLeft
			? UIKit.UISemanticContentAttribute.ForceRightToLeft
			: UIKit.UISemanticContentAttribute.ForceLeftToRight;
		SendMessage(UIKit.UIView.Appearance.Handle, ObjCRuntime.Selector.GetHandle("setSemanticContentAttribute:"), (nint)(long)direction);
#endif
	}

	public static void Choose(AppLanguage language) {
		if (language == Current) {
			return;
		}

		Preferences.Default.Set(LanguageKey, language.Tag);
#if ANDROID
		// Recreates the activity, which creates a new window in the chosen language.
		AndroidX.AppCompat.App.AppCompatDelegate.ApplicationLocales = AndroidX.Core.OS.LocaleListCompat.ForLanguageTags(language.Tag)!;
#else
#if IOS || MACCATALYST
		// UIKit mirrors a few things, such as the back arrow, only by the language the app was launched in.
		Foundation.NSUserDefaults.StandardUserDefaults.SetValueForKey(Foundation.NSArray.FromStrings(language.Tag), new Foundation.NSString("AppleLanguages"));
#endif
		(Microsoft.Maui.Controls.Application.Current as App)?.Reload();
#endif
	}

	public static string AcceptLanguage(string configured) => Current == AppLanguage.English ? configured : Current.Tag;

	private static AppLanguage? Chosen() {
#if ANDROID
		// From Android 13 the system stores the choice, and the user can also change it in the system settings.
		if (OperatingSystem.IsAndroidVersionAtLeast(33)) {
			return null;
		}
#endif
		return AppLanguage.FromTag(Preferences.Default.Get(LanguageKey, string.Empty));
	}

	// These honor the per-app language chosen in the system settings, not only the device language.
	private static string? DeviceLanguage() {
#if ANDROID
		return Java.Util.Locale.Default.Language;
#elif IOS || MACCATALYST
		return Foundation.NSBundle.MainBundle.PreferredLocalizations.FirstOrDefault();
#elif WINDOWS
		return StartupLanguage;
#else
		return null;
#endif
	}

#if IOS || MACCATALYST
	// .NET does not expose this property on the appearance proxy.
	[System.Runtime.InteropServices.DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")]
	private static extern void SendMessage(nint receiver, nint selector, nint value);
#endif
}