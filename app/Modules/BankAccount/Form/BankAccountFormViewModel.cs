using CommunityToolkit.Mvvm.ComponentModel;
using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Configs;
using FaraBank.NETClient.Core;
using FaraBank.NETClient.Modules.Authenticate;
using Microsoft.Extensions.Logging;

namespace FaraBank.NETClient.Modules.BankAccount.Form;

public partial class BankAccountFormViewModel : ViewModelBase
{
	private readonly Client api;
	private readonly ApiConfig apiConfig;
	private readonly IAuthContract auth;
	private readonly ILogger<BankAccountFormViewModel> logger;

	public BankAccountFormViewModel(IAuthContract auth, ApiConfig apiConfig, Client api, ILogger<BankAccountFormViewModel> logger) {
		this.api = api;
		this.apiConfig = apiConfig;
		this.auth = auth;
		this.logger = logger;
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
		try {
			BankEnterprises = await auth.Call(cancellationToken => api.BankEnterprisesAsync(apiConfig.ClientID, cancellationToken));
			logger.LogInformation("BankEnterprises: {Count}", BankEnterprises.Count());
		} catch (Exception exception) {
			logger.LogError(exception, "Error happened during Initialize.");
		}
	}
}