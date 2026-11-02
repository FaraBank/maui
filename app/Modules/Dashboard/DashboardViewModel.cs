using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaraBank.NETClient.Library.Core;

namespace FaraBank.NETClient.Application.Modules.Dashboard;

public partial class DashboardViewModel : ViewModelBase
{
	[ObservableProperty]
	public partial string Title { get; set; } = string.Empty;

	[RelayCommand]
	public async Task OpenBankAccountForm() {
		await Shell.Current.GoToAsync("BankAccountForm");
	}
}