using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaraBank.NETClient.Library.Core;
using FaraBank.NETClient.Library.Modules.Authenticate;
using FaraBank.NETClient.Library.Resources.Strings;

namespace FaraBank.NETClient.Application.Modules.Authenticate;

public partial class AuthenticateViewModel : ViewModelBase
{
	private readonly IAuthContract authProvider;

	public AuthenticateViewModel(IAuthContract authProvider) {
		this.authProvider = authProvider;
		_ = InitializeAsync();
	}

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Loading))]
	[NotifyPropertyChangedFor(nameof(Unauthenticated))]
	[NotifyPropertyChangedFor(nameof(Authenticated))]
	[NotifyPropertyChangedFor(nameof(Title))]
	public partial AuthStates? State { get; set; }

	public string Title => State switch {
		null => AppResources.AuthenticateLoading,
		AuthStates.Unauthenticated => AppResources.AuthenticateLogin,
		AuthStates.Authenticated => AppResources.AuthenticateContinue,
		_ => AppResources.AuthenticateUnknown,
	};

	public bool Loading => State is null;

	public bool Unauthenticated => State is AuthStates.Unauthenticated;

	public bool Authenticated => State is AuthStates.Authenticated;

	private async Task InitializeAsync() {
		State = await authProvider.StateAsync();
	}

	[RelayCommand]
	private Task Appearing() => InitializeAsync();

	[RelayCommand]
	private async Task Login() {
		await authProvider.LoginAsync();
		await InitializeAsync();
	}
}