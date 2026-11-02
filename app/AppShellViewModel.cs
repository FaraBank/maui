using CommunityToolkit.Mvvm.ComponentModel;
using FaraBank.NETClient.Library.Core;
using FaraBank.NETClient.Library.Modules.Authenticate;

namespace FaraBank.NETClient.Application;

public partial class AppShellViewModel : ViewModelBase
{
	private readonly IAuthContract authProvider;

	public AppShellViewModel(IAuthContract authProvider) {
		this.authProvider = authProvider;
		authProvider.SessionChanged += (_, _) => _ = RefreshAsync();
	}

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(AuthenticateDiscovering))]
	[NotifyPropertyChangedFor(nameof(Unauthenticated))]
	[NotifyPropertyChangedFor(nameof(Authenticated))]
	public partial AuthStates? State { get; set; }

	public bool AuthenticateDiscovering => State is null;

	public bool Unauthenticated => State is AuthStates.Unauthenticated;

	public bool Authenticated => State is AuthStates.Authenticated;

	public async Task RefreshAsync() {
		State = await authProvider.StateAsync();
	}
}