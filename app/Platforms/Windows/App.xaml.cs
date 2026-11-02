// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace FaraBank.NETClient.Application.WinUI;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : MauiWinUIApplication
{
	/// <summary>
	/// Initializes a new instance of the <see cref="App"/> class.
	/// </summary>
	public App() {
		this.InitializeComponent();
	}

	protected override MauiApp CreateMauiApp() => FaraBankProgram.CreateMauiApp();
}