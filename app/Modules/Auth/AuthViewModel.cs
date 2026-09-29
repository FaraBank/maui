using CommunityToolkit.Mvvm.ComponentModel;
using FaraBank.NETClient.Core;

namespace FaraBank.NETClient.Modules.Auth;

public partial class AuthViewModel : ViewModelBase
{
	[ObservableProperty]
	private bool state;
}