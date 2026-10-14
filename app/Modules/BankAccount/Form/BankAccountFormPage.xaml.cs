using FaraBank.NETClient.Modules.BankAccount.Form;
using System.Text.RegularExpressions;

namespace FaraBank.NETClient.Pages;

public partial class BankAccountFormPage : ContentPage
{
	private bool balanceFormatting;

	public BankAccountFormPage(BankAccountFormViewModel viewModel) {
		InitializeComponent();
		BindingContext = viewModel;
	}

	[GeneratedRegex(@"[\s\-\._\:\,]+")]
	private static partial Regex IbanExtraCharsRegex();

	[GeneratedRegex(@"\w{2}\d{24}")]
	private static partial Regex IbanRegex();

	private static string? ValidateIban(string value) {
		if (string.IsNullOrWhiteSpace(value)) {
			return "IBAN needed";
		}

		value = IbanExtraCharsRegex().Replace(value, string.Empty);
		return IbanRegex().IsMatch(value) ? null : "XX1234-5678-9012-3456-7890-1234";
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
			balanceFormatting = false;
		});
	}

	private void OnIbanUnfocused(object? sender, FocusEventArgs e) {
		var error = ValidateIban(IbanEntry.Text ?? string.Empty);
		IbanLayout.HasError = error is not null;
		IbanLayout.ErrorText = error ?? string.Empty;
	}
}