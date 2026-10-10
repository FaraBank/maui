using CommunityToolkit.Mvvm.ComponentModel;
using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Configs;
using FaraBank.NETClient.Core;
using FaraBank.NETClient.Modules.Auth;

namespace FaraBank.NETClient.Modules.BankAccount.Form;

public partial class BankAccountFormViewModel : ViewModelBase
{
	private readonly Client api;
	private readonly ApiConfig apiConfig;
	private readonly IAuthContract auth;

	public BankAccountFormViewModel(IAuthContract auth, ApiConfig apiConfig, Client api) {
		this.api = api;
		this.apiConfig = apiConfig;
		this.auth = auth;
		_ = Initialize();
	}

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Title))]
	public partial Guid? GlobalID { get; set; }

	public string Title => GlobalID.HasValue ? "Updating..." : "Creating";

	[ObservableProperty]
	public partial IEnumerable<BankEnterprisePublicPortable> BankEnterprises { get; set; } = [];

	[ObservableProperty]
	public partial string Name { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string Number { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string IBAN { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string Currency { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string Balance { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string Holder { get; set; } = string.Empty;

	[ObservableProperty]
	public partial BankEnterprisePublicPortable? BankEnterprise { get; set; }

	private async Task Initialize() {
		BankEnterprises = await auth.Call(cancellationToken => api.BankEnterprisesAsync(apiConfig.ClientID, cancellationToken));
		Console.WriteLine($"BankEnterprises: ${BankEnterprises.Count()}");
	}
}