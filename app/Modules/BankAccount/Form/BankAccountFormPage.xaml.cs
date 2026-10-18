using FaraBank.NETClient.Controls;
using FaraBank.NETClient.Modules.BankAccount.Form;
using FaraBank.NETClient.Primitives;
using FaraBank.NETClient.Resources.Strings;

namespace FaraBank.NETClient.Pages;

public partial class BankAccountFormPage : ContentPage
{
	private bool balanceFormatting;

	public BankAccountFormPage(BankAccountFormViewModel viewModel) {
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