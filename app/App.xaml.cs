using FaraBank.NETClient.Modules.Authenticate;

namespace FaraBank.NETClient;

public partial class App : Application
{
	public App() {
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState) {
		var authProvider = activationState!.Context.Services.GetRequiredService<IAuthContract>();
		return new Window(new AppShell(authProvider));
	}
}