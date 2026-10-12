using FaraBank.NETClient.Modules.Dashboard;

namespace FaraBank.NETClient.Pages;

public partial class DashboardPage : ContentPage
{
	public DashboardPage(DashboardViewModel model) {
		InitializeComponent();
		BindingContext = model;
	}
}