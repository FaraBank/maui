using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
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
	public partial string NameValue { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string NumberValue { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string IbanValue { get; set; } = string.Empty;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CurrencySymbol))]
	public partial string CurrencyValue { get; set; } = string.Empty;

	public string CurrencySymbol => CurrencyValue switch {
		"USD" => "$",
		"EUR" => "€",
		"GBP" => "£",
		"IRR" => "﷼",
		_ => string.Empty,
	};

	[ObservableProperty]
	public partial string BalanceValue { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string HolderValue { get; set; } = string.Empty;

	[ObservableProperty]
	public partial IEnumerable<string> Currencies { get; set; } = [nameof(Currency.IRR), nameof(Currency.EUR), nameof(Currency.USD), nameof(Currency.GBP)];

	[ObservableProperty]
	public partial IEnumerable<BankEnterprisePublicPortable> BankEnterprises { get; set; } = [];

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(BankEnterpriseName))]
	[NotifyPropertyChangedFor(nameof(BankEnterpriseLogo))]
	public partial BankEnterprisePublicPortable? BankEnterprise { get; set; }

	public string BankEnterpriseName => BankEnterprise?.Name ?? string.Empty;

	public string BankEnterpriseLogo => BankEnterprise?.Logo ?? string.Empty;

	[ObservableProperty]
	public partial string BankEnterprisesQuery { get; set; } = string.Empty;

	public IEnumerable<BankEnterprisePublicPortable> FilteredBankEnterprises => string.IsNullOrWhiteSpace(BankEnterprisesQuery)
		? BankEnterprises
		: BankEnterprises.Where(enterprise => enterprise.Name.Contains(BankEnterprisesQuery, StringComparison.OrdinalIgnoreCase));

	public async Task SelectBankEnterprise(BankEnterprisePublicPortable enterprise) {
		BankEnterprise = enterprise;
		await Shell.Current.GoToAsync("..");
	}

	partial void OnBankEnterprisesQueryChanged(string value) => OnPropertyChanged(nameof(FilteredBankEnterprises));

	partial void OnBankEnterprisesChanged(IEnumerable<BankEnterprisePublicPortable> value) => OnPropertyChanged(nameof(FilteredBankEnterprises));

	[RelayCommand]
	private async Task OpenBankEnterprises() {
		BankEnterprisesQuery = string.Empty;
		await Shell.Current.GoToAsync("BankEnterprisePicker");
	}

	[RelayCommand]
	private Task CloseBankEnterprises() => Shell.Current.GoToAsync("..");

	[RelayCommand]
	private Task SubmitForm() => Task.CompletedTask;

	private async Task Initialize() {
		try {
			var enterprises = await auth.Call(cancellationToken => api.BankEnterprisesAsync(apiConfig.ClientID, cancellationToken));
			foreach (var enterprise in enterprises) {
				enterprise.Logo = LogoUrl(enterprise.Logo);
			}

			BankEnterprises = enterprises;
			logger.LogInformation("BankEnterprises: {Count}", BankEnterprises.Count());
		} catch (Exception exception) {
			logger.LogError(exception, "Error happened during Initialize.");
		}
	}

	private string LogoUrl(string? logo) {
		if (string.IsNullOrWhiteSpace(logo) || logo.Contains("X-FB-CLIENT=", StringComparison.Ordinal)) {
			return logo ?? string.Empty;
		}

		var absolute = logo;
		if (!Uri.TryCreate(logo, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)) {
			var path = logo.StartsWith('/') ? logo[1..] : logo;
			absolute = $"{apiConfig.BaseUrl.TrimEnd('/')}/{path}";
		}

		var separator = absolute.Contains('?', StringComparison.Ordinal) ? "&" : "?";
		return $"{absolute}{separator}X-FB-CLIENT={Uri.EscapeDataString(apiConfig.ClientID)}";
	}
}