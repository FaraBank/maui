using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Library.Modules.BankAccount.Form;

namespace FaraBank.NETClient.Application.Pages;

public partial class BankEnterprisePickerPage : ContentPage
{
	public BankEnterprisePickerPage(BankAccountFormViewModel viewModel) {
		InitializeComponent();
		BindingContext = viewModel;
	}

	private async void OnEnterpriseTapped(object? sender, TappedEventArgs e) {
		if (e.Parameter is not BankEnterprisePublicPortable enterprise || BindingContext is not BankAccountFormViewModel viewModel) {
			return;
		}

		await viewModel.SelectBankEnterprise(enterprise);
	}
}