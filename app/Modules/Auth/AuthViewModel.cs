using CommunityToolkit.Mvvm.ComponentModel;
using FaraBank.NETClient.Core;

namespace FaraBank.NETClient.Modules.Auth;

public partial class AuthViewModel : ViewModelBase
{
	private readonly IAuthContract authProvider;

	[ObservableProperty]
	private AuthStates? state;

	public AuthViewModel(IAuthContract authProvider) {
		this.authProvider = authProvider;
		state = this.authProvider.StateAsync().Result;
	}

	public string Title => State switch {
		null => "Loading",
		AuthStates.Unauthenticated => "Login",
		AuthStates.Authenticated => "Continue",
		_ => "Unknown",
	};

	public bool Loading => State is null;

	public bool Unauthenticated => State is AuthStates.Unauthenticated;

	public bool Authenticated => State is AuthStates.Authenticated;
}