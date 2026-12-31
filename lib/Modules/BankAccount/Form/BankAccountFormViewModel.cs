using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Library.Api;
using FaraBank.NETClient.Library.Configs;
using FaraBank.NETClient.Library.Core;
using FaraBank.NETClient.Library.Modules.BankEnterprise;
using FaraBank.NETClient.Library.Modules.Currency;
using FaraBank.NETClient.Library.Primitives;
using FaraBank.NETClient.Library.Resources.Strings;
using Microsoft.Extensions.Logging;
using NodaTime;
using System.Globalization;

namespace FaraBank.NETClient.Library.Modules.BankAccount.Form;

public partial class BankAccountFormViewModel : ViewModelBase
{
	private readonly IVersion1PublicClient api;
	private readonly ApiConfig apiConfig;
	private readonly IBankAccountContract bankAccounts;
	private readonly IBankEnterpriseContract bankEnterprises;
	private readonly ICurrencyContract currencyProvider;
	private readonly ILogger<BankAccountFormViewModel> logger;
	private readonly IAppNavigator navigator;
	private string language = CultureInfo.CurrentUICulture.Name;

	public BankAccountFormViewModel(
		ApiConfig apiConfig,
		IVersion1PublicClient api,
		IBankAccountContract bankAccounts,
		IBankEnterpriseContract bankEnterprises,
		ICurrencyContract currencyProvider,
		ILogger<BankAccountFormViewModel> logger,
		IAppNavigator navigator
	) {
		this.api = api;
		this.apiConfig = apiConfig;
		this.bankAccounts = bankAccounts;
		this.bankEnterprises = bankEnterprises;
		this.currencyProvider = currencyProvider;
		this.logger = logger;
		this.navigator = navigator;
		Initialization = Initialize();
	}

	public Task Initialization { get; private set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Title))]
	public partial Guid? GlobalID { get; set; }

	public string Title => GlobalID.HasValue ? AppResources.BankAccountFormUpdating : AppResources.BankAccountFormCreating;

	[ObservableProperty]
	public partial string HelperValue { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string NumberValue { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string IbanValue { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string IbanError { get; private set; } = string.Empty;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(SelectedCurrency))]
	public partial IList<CurrencyChoice> Currencies { get; set; } = [];

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CurrencySymbol))]
	[NotifyPropertyChangedFor(nameof(SelectedCurrency))]
	public partial CurrencyPublicPortable? CurrencyValue { get; set; }

	public CurrencyChoice? SelectedCurrency {
		get => CurrencyValue is null ? null : Currencies.FirstOrDefault(choice => choice.Currency.Key == CurrencyValue.Key);
		set => CurrencyValue = value?.Currency;
	}

	public string? CurrencySymbol => CurrencyValue?.Symbol;

	[ObservableProperty]
	public partial string CurrencyError { get; private set; } = string.Empty;

	[ObservableProperty]
	public partial string BalanceValue { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string HolderValue { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string CustomerIdValue { get; set; } = string.Empty;

	[ObservableProperty]
	public partial string CommentValue { get; set; } = string.Empty;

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

	// Loads bank and currency names again when the app language has changed since they were loaded.
	public void RefreshLanguage() {
		if (language == CultureInfo.CurrentUICulture.Name) {
			return;
		}

		language = CultureInfo.CurrentUICulture.Name;
		IbanError = string.Empty;
		CurrencyError = string.Empty;
		BankEnterpriseError = string.Empty;
		OnPropertyChanged(nameof(Title));
		Initialization = Initialize();
	}

	public async Task SelectBankEnterprise(BankEnterprisePublicPortable enterprise) {
		BankEnterprise = enterprise;
		await navigator.GoToAsync("..");
	}

	partial void OnBankEnterprisesQueryChanged(string value) => OnPropertyChanged(nameof(FilteredBankEnterprises));

	partial void OnBankEnterprisesChanged(IEnumerable<BankEnterprisePublicPortable> value) {
		OnPropertyChanged(nameof(FilteredBankEnterprises));
		if (BankEnterprise is { } chosen) {
			BankEnterprise = value.FirstOrDefault(enterprise => enterprise.GlobalID == chosen.GlobalID) ?? chosen;
		}
	}

	[RelayCommand]
	private async Task OpenBankEnterprises() {
		BankEnterprisesQuery = string.Empty;
		await navigator.GoToAsync("BankEnterprisePicker");
	}

	[RelayCommand]
	private Task CloseBankEnterprises() => navigator.GoToAsync("..");

	[RelayCommand]
	private async Task SubmitForm() {
		bool anyError = false;
		if (BankEnterprise == null) {
			BankEnterpriseError = AppResources.BankAccountFormBankNeeded;
			anyError = true;
		}

		var iban = Iban.TryParse(IbanValue);
		if (iban is null) {
			IbanError = AppResources.BankAccountFormIbanUnsupported;
			anyError = true;
		}

		if (CurrencyValue is null) {
			CurrencyError = AppResources.BankAccountFormCurrencyUnsupported;
			anyError = true;
		}

		if (anyError) {
			return;
		}

		var enterprise = BankEnterprise!;
		var created = await api.BankAccountsPOSTAsync(apiConfig.ClientID, new BankAccountPublicInput() {
			BankEnterpriseGlobalID = enterprise.GlobalID,
			Iban = iban!.Value,
			Currency = CurrencyValue!.Key,
			HolderName = HolderValue,
			HelperName = HelperValue,
			Number = NumberValue,
			Comment = CommentValue,
			CustomerID = CustomerIdValue,
		});
		var now = SystemClock.Instance.GetCurrentInstant();
		await bankAccounts.SaveAsync(new BankAccountEntity {
			GlobalID = created.GlobalID,
			SyncForced = created.SyncForced,
			Created = now,
			Updated = now,
			Currency = created.Currency.ToString(),
			HelperName = created.HelperName,
			HolderName = created.HolderName,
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
		await Task.WhenAll(WatchBankEnterprises(), WatchCurrencies());
	}

	private async Task WatchBankEnterprises() {
		await foreach (var enterprises in bankEnterprises.WatchAsync()) {
			BankEnterprises = enterprises;
		}
	}

	private async Task WatchCurrencies() {
		await foreach (var currencies in currencyProvider.WatchAsync()) {
			Currencies = currencies.Select(currency => new CurrencyChoice(currency)).ToList();
		}
	}
}