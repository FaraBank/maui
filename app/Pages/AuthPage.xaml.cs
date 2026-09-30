using FaraBank.NETClient.Modules.Auth;

namespace FaraBank.NETClient.Pages;

public partial class AuthPage : ContentPage
{
	public AuthPage(AuthViewModel model) {
		InitializeComponent();
		BindingContext = model;
	}
}