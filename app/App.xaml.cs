using FaraBank.NETClient.Application.Resources.Strings;
using FaraBank.NETClient.Library.Resources.Strings;

namespace FaraBank.NETClient.Application;

public partial class App : Microsoft.Maui.Controls.Application
{
	public App() {
		InitializeComponent();
	}

	// Shows the app again from the start, so every string and the layout direction are read again.
	public void Reload() {
		AppCulture.Apply();
		var viewModel = IPlatformApplication.Current!.Services.GetRequiredService<AppShellViewModel>();
		foreach (var window in Windows) {
			(window.Page as AppShell)?.Detach();
			window.FlowDirection = Direction();
			window.Page = CreateShell(viewModel);
		}
	}

	protected override Window CreateWindow(IActivationState? activationState) {
		// Android recreates the activity in the same process when the language changes.
		AppCulture.Apply();
		var viewModel = activationState!.Context.Services.GetRequiredService<AppShellViewModel>();
		var shell = CreateShell(viewModel);
		var window = new Window(shell) {
			FlowDirection = Direction(),
		};
		window.Destroying += (_, _) => (window.Page as AppShell)?.Detach();
		return window;
	}

	// The iOS drawer reads the direction from the shell itself, not from the window.
	private static AppShell CreateShell(AppShellViewModel viewModel) => new(viewModel) {
		FlowDirection = Direction(),
	};

	private static FlowDirection Direction() {
		if (!Enum.TryParse(AppResources.PageDirection, out FlowDirection direction) || direction == FlowDirection.MatchParent) {
			throw new InvalidOperationException($"PageDirection resource '{AppResources.PageDirection}' must be LeftToRight or RightToLeft.");
		}

		return direction;
	}
}