using FaraBank.NETClient.Modules.Authenticate;

namespace FaraBank.NETClient.Pages;

public partial class AuthenticatePage : ContentPage
{
	public AuthenticatePage(AuthenticateViewModel model) {
		InitializeComponent();
		BindingContext = model;
	}
}