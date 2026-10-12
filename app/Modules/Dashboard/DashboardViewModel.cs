using CommunityToolkit.Mvvm.ComponentModel;
using FaraBank.NETClient.Core;

namespace FaraBank.NETClient.Modules.Dashboard;

public partial class DashboardViewModel : ViewModelBase
{
	[ObservableProperty]
	public partial string Title { get; set; } = string.Empty;
}