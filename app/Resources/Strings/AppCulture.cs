using System.Globalization;

namespace FaraBank.NETClient.Application.Resources.Strings;

public static class AppCulture
{
	public const string Name = "en";

	public static void Apply() {
		var culture = CultureInfo.GetCultureInfo(Name);
		CultureInfo.DefaultThreadCurrentCulture = culture;
		CultureInfo.DefaultThreadCurrentUICulture = culture;
		CultureInfo.CurrentCulture = culture;
		CultureInfo.CurrentUICulture = culture;
	}
}