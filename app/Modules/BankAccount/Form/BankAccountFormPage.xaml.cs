using FaraBank.NETClient.Library.Controls;
using FaraBank.NETClient.Library.Modules.BankAccount.Form;
using FaraBank.NETClient.Library.Primitives;
using FaraBank.NETClient.Library.Resources.Strings;

namespace FaraBank.NETClient.Application.Pages;

public partial class BankAccountFormPage : ContentPage
{
	private bool balanceFormatting;

	public BankAccountFormPage(BankAccountFormViewModel viewModel) {
		viewModel.RefreshLanguage();
		InitializeComponent();
		BindingContext = viewModel;
	}

	private void OnBalanceTextChanged(object? sender, TextChangedEventArgs e) {
		if (balanceFormatting || sender is not Entry entry) {
			return;
		}

		if (BalanceGrouping.Format(e.NewTextValue ?? string.Empty) == (e.NewTextValue ?? string.Empty)) {
			return;
		}

		Dispatcher.Dispatch(() => {
			if (balanceFormatting) {
				return;
			}

			var current = entry.Text ?? string.Empty;
			var formatted = BalanceGrouping.Format(current);
			if (formatted == current) {
				return;
			}

			var cursor = BalanceGrouping.Cursor(e.OldTextValue, current, formatted, entry.CursorPosition);
			balanceFormatting = true;
			entry.Text = formatted;
			entry.CursorPosition = cursor;
			entry.SelectionLength = 0;
			BalanceCursor.Text = cursor.ToString(System.Globalization.CultureInfo.InvariantCulture);
			balanceFormatting = false;
		});
	}

	private void OnIbanUnfocused(object? sender, FocusEventArgs e) {
		var text = IbanField.Text ?? string.Empty;
		string error;
		if (string.IsNullOrWhiteSpace(text)) {
			error = AppResources.BankAccountFormIbanNeeded;
		} else if (Iban.TryParse(text) is null) {
			error = IbanMask.Pattern;
		} else {
			error = string.Empty;
		}

		IbanLayout.HasError = error.Length > 0;
		IbanLayout.ErrorText = error;
	}
}