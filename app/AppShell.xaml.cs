using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using FaraBank.NETClient.Application.Pages;
using FaraBank.NETClient.Application.Resources.Strings;
using FaraBank.NETClient.Library.Configs;
using System.ComponentModel;
using Font = Microsoft.Maui.Font;

namespace FaraBank.NETClient.Application;

public partial class AppShell : Shell
{
	private readonly AppShellViewModel viewModel;
	private readonly object navigationLock = new();
	private Task navigation = Task.CompletedTask;
	private int started;

	public AppShell(AppShellViewModel viewModel) {
		this.viewModel = viewModel;
		InitializeComponent();
		viewModel.PropertyChanged += OnViewModelPropertyChanged;
		Loaded += OnLoaded;
		Routing.RegisterRoute("BankAccountForm", typeof(BankAccountFormPage));
		Routing.RegisterRoute("BankEnterprisePicker", typeof(BankEnterprisePickerPage));
	}

	public static async Task DisplaySnackbarAsync(string message) {
		using CancellationTokenSource cancellationTokenSource = new();

		var snackbarOptions = new SnackbarOptions {
			BackgroundColor = Color.FromArgb("#FF3300"),
			TextColor = Colors.White,
			ActionButtonTextColor = Colors.Yellow,
			CornerRadius = new CornerRadius(0),
			Font = Font.SystemFontOfSize(18),
			ActionButtonFont = Font.SystemFontOfSize(14),
		};

		var snackbar = Snackbar.Make(message, visualOptions: snackbarOptions);

		await snackbar.Show(cancellationTokenSource.Token);
	}

	public static async Task DisplayToastAsync(string message) {
		// Toast is currently not working in MCT on Windows
		if (OperatingSystem.IsWindows()) {
			return;
		}

		var toast = Toast.Make(message, textSize: 18);

		using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
		await toast.Show(cts.Token);
	}

#pragma warning disable S2325
	public void ThemeSegmentedControl_Loaded(object? sender, EventArgs e) {
#pragma warning restore S2325
		if (sender is Syncfusion.Maui.Toolkit.SegmentedControl.SfSegmentedControl control) {
			var currentTheme = Microsoft.Maui.Controls.Application.Current!.RequestedTheme;
			control.SelectedIndex = currentTheme == AppTheme.Light ? 0 : 1;
		}
	}

#pragma warning disable S2325
	public void SfSegmentedControl_SelectionChanged(object? sender, Syncfusion.Maui.Toolkit.SegmentedControl.SelectionChangedEventArgs e) {
#pragma warning restore S2325
		Microsoft.Maui.Controls.Application.Current!.UserAppTheme = e.NewIndex == 0 ? AppTheme.Light : AppTheme.Dark;
	}

#pragma warning disable S2325
	public void LanguageButton_Loaded(object? sender, EventArgs e) {
#pragma warning restore S2325
		if (sender is Button { CommandParameter: AppLanguage language } button) {
			SemanticProperties.SetDescription(button, language.Label);
			if (language == AppCulture.Current) {
				button.Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["ChosenLanguageButton"];
			}
		}
	}

	public void LanguageButton_Clicked(object? sender, EventArgs e) {
		if (sender is Button { CommandParameter: AppLanguage language }) {
			Dispatcher.Dispatch(() => AppCulture.Choose(language));
		}
	}

	public void Detach() => viewModel.PropertyChanged -= OnViewModelPropertyChanged;

	private void OnLoaded(object? sender, EventArgs e) {
		if (Interlocked.Exchange(ref started, 1) != 0) {
			return;
		}

		// The view model outlives a recreated window, so its state may already be known and not change again.
		QueueNavigation();
		_ = viewModel.RefreshAsync();
	}

	private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e) {
		if (e.PropertyName != nameof(AppShellViewModel.State)) {
			return;
		}

		QueueNavigation();
	}

	private void QueueNavigation() {
		lock (navigationLock) {
			navigation = NavigateToCurrentStateAsync(navigation);
		}
	}

	private async Task NavigateToCurrentStateAsync(Task previous) {
		try {
			await previous;
		} catch (Exception exception) {
			Console.WriteLine(exception);
		}

		try {
			await MainThread.InvokeOnMainThreadAsync(ShowForStateAsync);
		} catch (Exception exception) {
			Console.WriteLine(exception);
		}
	}

	// Show the destination before hiding the active item. Hiding the active ShellContent throws.
	private async Task ShowForStateAsync() {
		if (viewModel.AuthenticateDiscovering) {
			return;
		}

		if (viewModel.Authenticated) {
			if (DashboardContent.IsVisible && !ProcessingContent.IsVisible && !AuthenticateContent.IsVisible) {
				return;
			}

			DashboardContent.IsVisible = true;
			await GoToAsync("///baf");
			ProcessingContent.IsVisible = false;
			AuthenticateContent.IsVisible = false;
			return;
		}

		if (viewModel.Unauthenticated) {
			if (AuthenticateContent.IsVisible && !ProcessingContent.IsVisible && !DashboardContent.IsVisible) {
				return;
			}

			AuthenticateContent.IsVisible = true;
			await GoToAsync("///auth");
			ProcessingContent.IsVisible = false;
			DashboardContent.IsVisible = false;
		}
	}
}