using System.Globalization;
using System.Resources;

namespace FaraBank.NETClient.Resources.Strings;

public static class AppResources
{
	private static readonly ResourceManager Resources = new("FaraBank.NETClient.Resources.Strings.AppResources", typeof(AppResources).Assembly);

	public static string AppTitle => Text(nameof(AppTitle));

	public static string PageDirection => Text(nameof(PageDirection));

	public static string ShellStart => Text(nameof(ShellStart));

	public static string ShellLogin => Text(nameof(ShellLogin));

	public static string ShellDashboard => Text(nameof(ShellDashboard));

	public static string ShellAuthenticationDescription => Text(nameof(ShellAuthenticationDescription));

	public static string ShellAuthenticationHint => Text(nameof(ShellAuthenticationHint));

	public static string ShellDashboardDescription => Text(nameof(ShellDashboardDescription));

	public static string ShellDashboardHint => Text(nameof(ShellDashboardHint));

	public static string ShellLightMode => Text(nameof(ShellLightMode));

	public static string ShellDarkMode => Text(nameof(ShellDarkMode));

	public static string ProcessingTitle => Text(nameof(ProcessingTitle));

	public static string ProcessingMessage => Text(nameof(ProcessingMessage));

	public static string DashboardTitle => Text(nameof(DashboardTitle));

	public static string DashboardMessage => Text(nameof(DashboardMessage));

	public static string DashboardAddBankAccount => Text(nameof(DashboardAddBankAccount));

	public static string AuthenticateLoginOrRegister => Text(nameof(AuthenticateLoginOrRegister));

	public static string AuthenticateLoading => Text(nameof(AuthenticateLoading));

	public static string AuthenticateLogin => Text(nameof(AuthenticateLogin));

	public static string AuthenticateContinue => Text(nameof(AuthenticateContinue));

	public static string AuthenticateUnknown => Text(nameof(AuthenticateUnknown));

	public static string BankEnterprisePickerTitle => Text(nameof(BankEnterprisePickerTitle));

	public static string BankEnterprisePickerClose => Text(nameof(BankEnterprisePickerClose));

	public static string BankEnterprisePickerSearch => Text(nameof(BankEnterprisePickerSearch));

	public static string BankAccountFormCreating => Text(nameof(BankAccountFormCreating));

	public static string BankAccountFormUpdating => Text(nameof(BankAccountFormUpdating));

	public static string BankAccountFormBankHint => Text(nameof(BankAccountFormBankHint));

	public static string BankAccountFormIbanHint => Text(nameof(BankAccountFormIbanHint));

	public static string BankAccountFormCurrencyHint => Text(nameof(BankAccountFormCurrencyHint));

	public static string BankAccountFormOptionalDetails => Text(nameof(BankAccountFormOptionalDetails));

	public static string BankAccountFormNameHint => Text(nameof(BankAccountFormNameHint));

	public static string BankAccountFormNumberHint => Text(nameof(BankAccountFormNumberHint));

	public static string BankAccountFormHolderHint => Text(nameof(BankAccountFormHolderHint));

	public static string BankAccountFormBalanceHint => Text(nameof(BankAccountFormBalanceHint));

	public static string BankAccountFormSubmit => Text(nameof(BankAccountFormSubmit));

	public static string BankAccountFormBankNeeded => Text(nameof(BankAccountFormBankNeeded));

	public static string BankAccountFormIbanNeeded => Text(nameof(BankAccountFormIbanNeeded));

	public static string BankAccountFormIbanUnsupported => Text(nameof(BankAccountFormIbanUnsupported));

	public static string BankAccountFormCurrencyUnsupported => Text(nameof(BankAccountFormCurrencyUnsupported));

	private static string Text(string name) {
		return Resources.GetString(name, CultureInfo.CurrentUICulture) ?? name;
	}
}