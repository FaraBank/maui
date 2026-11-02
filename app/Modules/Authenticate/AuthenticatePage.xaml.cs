using FaraBank.NETClient.Application.Modules.Authenticate;

namespace FaraBank.NETClient.Application.Pages;

public partial class AuthenticatePage : ContentPage
{
	public AuthenticatePage(AuthenticateViewModel model) {
		InitializeComponent();
		BindingContext = model;
	}
}