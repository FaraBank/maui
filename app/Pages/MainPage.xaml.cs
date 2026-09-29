using MainPageModel = FaraBank.NETClient.PageModels.MainPageModel;

namespace FaraBank.NETClient.Pages;

public partial class MainPage : ContentPage
{
	public MainPage(MainPageModel model) {
		InitializeComponent();
		BindingContext = model;
	}
}