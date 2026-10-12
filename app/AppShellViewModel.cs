using CommunityToolkit.Mvvm.ComponentModel;
using FaraBank.NETClient.Core;
using FaraBank.NETClient.Modules.Authenticate;

namespace FaraBank.NETClient;

public partial class AppShellViewModel : ViewModelBase
{
	private readonly IAuthContract authProvider;

	public AppShellViewModel(IAuthContract authProvider) {
		this.authProvider = authProvider;
		_ = InitializeAsync();
	}

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(AuthenticateDiscovering))]
	[NotifyPropertyChangedFor(nameof(Unauthenticated))]
	[NotifyPropertyChangedFor(nameof(Authenticated))]
	public partial AuthStates? State { get; set; }

	public bool AuthenticateDiscovering => State is null;

	public bool Unauthenticated => State is AuthStates.Unauthenticated;

	public bool Authenticated => State is AuthStates.Authenticated;

	private async Task InitializeAsync() {
		State = await authProvider.StateAsync();
	}
}