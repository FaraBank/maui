using FaraBank.NETClient.Resources.Strings;

namespace FaraBank.NETClient;

public partial class App : Application
{
	public App() {
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState) {
		var viewModel = activationState!.Context.Services.GetRequiredService<AppShellViewModel>();
		return new Window(new AppShell(viewModel)) {
			FlowDirection = Direction(),
		};
	}

	private static FlowDirection Direction() {
		if (!Enum.TryParse(AppResources.PageDirection, out FlowDirection direction) || direction == FlowDirection.MatchParent) {
			throw new InvalidOperationException($"PageDirection resource '{AppResources.PageDirection}' must be LeftToRight or RightToLeft.");
		}

		return direction;
	}
}