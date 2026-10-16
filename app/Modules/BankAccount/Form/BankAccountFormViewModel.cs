using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Configs;
using FaraBank.NETClient.Core;
using FaraBank.NETClient.Modules.BankEnterprise;
using FaraBank.NETClient.Modules.LocalizedResource;
using FaraBank.NETClient.Primitives;
using Microsoft.Extensions.Logging;
using NodaTime;

namespace FaraBank.NETClient.Modules.BankAccount.Form;

public partial class BankAccountFormViewModel : ViewModelBase
{
	private readonly Client api;
	private readonly ApiConfig apiConfig;
	private readonly ILocalizedResourceContract localizedResourceProvider;
	private readonly IBankAccountContract bankAccounts;
	private readonly IBankEnterpriseContract bankEnterprises;
	private readonly ILogger<BankAccountFormViewModel> logger;

	public BankAccountFormViewModel(
		ApiConfig apiConfig,
		Client api,
		ILocalizedResourceContract localizedResourceProvider,
		IBankAccountContract bankAccounts,
		IBankEnterpriseContract bankEnterprises,
		ILogger<BankAccountFormViewModel> logger
	) {
		this.api = api;
		this.apiConfig = apiConfig;
		this.localizedResourceProvider = localizedResourceProvider;
		this.bankAccounts = bankAccounts;
		this.bankEnterprises = bankEnterprises;
		this.logger = logger;
		Initialization = Initialize();
	}

	public Task Initialization { get; }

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
	public partial string IbanError { get; private set; } = string.Empty;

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
	public partial string CurrencyError { get; private set; } = string.Empty;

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

	public string BankEnterpriseError { get; private set; } = string.Empty;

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
	private async Task SubmitForm() {
		bool anyError = false;
		if (BankEnterprise == null) {
			BankEnterpriseError = localizedResourceProvider.Localized("BankAccountForm.BankNeededMessage");
			anyError = true;
		}

		var iban = Iban.TryParse(IbanValue);
		if (iban is null) {
			IbanError = localizedResourceProvider.Localized("BankAccountForm.IbanUnsupportedMessage");
			anyError = true;
		}

		if (!Enum.TryParse<Currency>(CurrencyValue, out var currency)) {
			CurrencyError = localizedResourceProvider.Localized("BankAccountForm.IbanUnsupportedMessage");
			anyError = true;
		}

		if (anyError) {
			return;
		}

		var enterprise = BankEnterprise!;
		var created = await api.BankAccountsPOSTAsync(apiConfig.ClientID, new BankAccountOwnerInput() {
			BankEnterpriseGlobalID = enterprise.GlobalID,
			Iban = iban!.Value,
			Currency = currency,
			Name = NameValue,
			Number = NumberValue,
		});
		var now = SystemClock.Instance.GetCurrentInstant();
		await bankAccounts.SaveAsync(new BankAccountEntity {
			GlobalID = created.GlobalID,
			SyncForced = created.SyncForced,
			Created = now,
			Updated = now,
			Currency = created.Currency.ToString(),
			Name = created.Name,
			BalanceSigned = (decimal)created.BalanceSigned,
			BalanceAbsolute = (decimal)created.BalanceAbsolute,
			Number = created.Number,
			Iban = created.Iban ?? string.Empty,
			CustomerID = created.CustomerID,
			Comment = created.Comment,
			BankEnterpriseGlobalID = enterprise.GlobalID,
			BankName = enterprise.Name,
			BankBic = enterprise.Bic,
			BankLogo = enterprise.Logo,
		});

		logger.LogInformation("Saved bank account {GlobalID}", created.GlobalID);
	}

	private async Task Initialize() {
		await foreach (var enterprises in bankEnterprises.WatchAsync()) {
			BankEnterprises = enterprises;
		}
	}
}