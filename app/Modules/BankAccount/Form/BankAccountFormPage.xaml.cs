using FaraBank.NETClient.Modules.BankAccount.Form;
using System.ComponentModel;
using System.Text.RegularExpressions;

namespace FaraBank.NETClient.Pages;

public partial class BankAccountFormPage : ContentPage
{
	public BankAccountFormPage(BankAccountFormViewModel viewModel) {
		InitializeComponent();
		BindingContext = viewModel;
	}

	protected override void OnAppearing() {
		base.OnAppearing();
		if (BindingContext is BankAccountFormViewModel viewModel) {
			viewModel.PropertyChanged += OnViewModelPropertyChanged;
		}

		ApplyLogoInset();
	}

	protected override void OnDisappearing() {
		if (BindingContext is BankAccountFormViewModel viewModel) {
			viewModel.PropertyChanged -= OnViewModelPropertyChanged;
		}

		base.OnDisappearing();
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
		return IbanRegex().IsMatch(value) ? null : "IBAN is not well formatted (2 letter country code+24 letter number with optional separators)";
	}

	private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e) {
		if (e.PropertyName == nameof(BankAccountFormViewModel.BankEnterpriseLogo)) {
			ApplyLogoInset();
		}
	}

	private void OnBankEnterpriseEntryHandlerChanged(object? sender, EventArgs e) => ApplyLogoInset();

	private void ApplyLogoInset() {
		if (BankEnterpriseEntry.Handler?.PlatformView is null) {
			return;
		}

		var hasLogo = BindingContext is BankAccountFormViewModel viewModel && !string.IsNullOrWhiteSpace(viewModel.BankEnterpriseLogo);
		const int inset = 40;

#if IOS || MACCATALYST
		if (BankEnterpriseEntry.Handler.PlatformView is UIKit.UITextField field) {
			field.LeftView = hasLogo ? new UIKit.UIView(new CoreGraphics.CGRect(0, 0, inset, 1)) : null;
			field.LeftViewMode = hasLogo ? UIKit.UITextFieldViewMode.Always : UIKit.UITextFieldViewMode.Never;
		}
#elif ANDROID
		if (BankEnterpriseEntry.Handler.PlatformView is Android.Widget.EditText edit) {
			var horizontal = hasLogo ? (int)(inset * DeviceDisplay.MainDisplayInfo.Density) : 0;
			edit.SetPadding(horizontal, edit.PaddingTop, edit.PaddingRight, edit.PaddingBottom);
		}
#endif
	}

	private void OnIbanUnfocused(object? sender, FocusEventArgs e) {
		var error = ValidateIban(IbanEntry.Text ?? string.Empty);
		IbanError.Text = error ?? string.Empty;
		IbanError.IsVisible = error is not null;
	}
}