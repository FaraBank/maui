using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using FaraBank.NETClient.Modules.Authenticate;
using Font = Microsoft.Maui.Font;

namespace FaraBank.NETClient;

public partial class AppShell : Shell
{
	private readonly IAuthContract authProvider;

	public AppShell(IAuthContract authProvider) {
		this.authProvider = authProvider;
		InitializeComponent();
		BindingContext = this;
		_ = InitAsync();
	}

	public bool Unauthenticated { get; private set; }

	public bool Authenticated { get; private set; }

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
			var currentTheme = Application.Current!.RequestedTheme;
			control.SelectedIndex = currentTheme == AppTheme.Light ? 0 : 1;
		}
	}

#pragma warning disable S2325
	public void SfSegmentedControl_SelectionChanged(object? sender, Syncfusion.Maui.Toolkit.SegmentedControl.SelectionChangedEventArgs e) {
#pragma warning restore S2325
		Application.Current!.UserAppTheme = e.NewIndex == 0 ? AppTheme.Light : AppTheme.Dark;
	}

	private async Task InitAsync() {
		var state = await authProvider.StateAsync();
		Authenticated = state is AuthStates.Authenticated;
		Unauthenticated = state is AuthStates.Unauthenticated;
	}
}