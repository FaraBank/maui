namespace FaraBank.NETClient;

public partial class App : Application
{
	public App() {
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState) {
		var viewModel = activationState!.Context.Services.GetRequiredService<AppShellViewModel>();
		return new Window(new AppShell(viewModel));
	}
}