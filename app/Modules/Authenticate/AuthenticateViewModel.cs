using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaraBank.NETClient.Core;

namespace FaraBank.NETClient.Modules.Authenticate;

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
		null => "Loading",
		AuthStates.Unauthenticated => "Login",
		AuthStates.Authenticated => "Continue",
		_ => "Unknown",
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

	[RelayCommand]
	private async Task Logout() {
		await authProvider.LogoutAsync();
		await InitializeAsync();
	}

	partial void OnStateChanged(AuthStates? value) {
		if (value is not AuthStates.Authenticated || Shell.Current is null) {
			return;
		}

		MainThread.BeginInvokeOnMainThread(async () => {
			await Shell.Current.GoToAsync("///baf");
		});
	}
}