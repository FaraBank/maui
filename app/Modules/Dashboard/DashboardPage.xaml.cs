using FaraBank.NETClient.Application.Modules.Dashboard;

namespace FaraBank.NETClient.Application.Pages;

public partial class DashboardPage : ContentPage
{
	public DashboardPage(DashboardViewModel model) {
		InitializeComponent();
		BindingContext = model;
	}
}