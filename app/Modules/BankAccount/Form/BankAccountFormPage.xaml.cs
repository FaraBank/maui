using FaraBank.NETClient.Modules.BankAccount.Form;

namespace FaraBank.NETClient.Pages;

public partial class BankAccountFormPage : ContentPage
{
	public BankAccountFormPage(BankAccountFormViewModel viewModel) {
		InitializeComponent();
		BindingContext = viewModel;
	}
}