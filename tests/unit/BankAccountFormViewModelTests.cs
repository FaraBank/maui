using System.Globalization;
using System.Runtime.CompilerServices;
using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Library.Configs;
using FaraBank.NETClient.Library.Core;
using FaraBank.NETClient.Library.Modules.BankAccount;
using FaraBank.NETClient.Library.Modules.BankAccount.Form;
using FaraBank.NETClient.Library.Modules.BankEnterprise;
using FaraBank.NETClient.Library.Modules.Currency;
using FaraBank.NETClient.Library.Resources.Strings;
using Microsoft.Extensions.Logging.Abstractions;

namespace FaraBank.NETClient.Tests;

public sealed class BankAccountFormViewModelTests
{
	private const string ValidIban = "IR820540102680020817909002";

	private Client client = null!;

	private EnterpriseSource enterprises = null!;

	private BankAccountFormViewModel viewModel = null!;

	[SetUp]
	public async Task SetUp() {
		client = new Client();
		enterprises = new EnterpriseSource();
		viewModel = new BankAccountFormViewModel(
			new ApiConfig("client"),
			client,
			new SavedAccounts(),
			enterprises,
			new CurrencySource(),
			NullLogger<BankAccountFormViewModel>.Instance,
			new Nowhere());
		await viewModel.Initialization;
	}

	[TestCase("USD", "$")]
	[TestCase("EUR", "€")]
	[TestCase("GBP", "£")]
	[TestCase("IRR", "﷼")]
	[TestCase("XYZ", "")]
	public void MapsCurrencySymbols(string currency, string symbol) {
		viewModel.CurrencyValue = new CurrencyPublicPortable { Key = currency, Symbol = symbol };

		Assert.That(viewModel.CurrencySymbol, Is.EqualTo(symbol));
	}

	[Test]
	public void TitlesANewAccountUntilItHasAnId() {
		Assert.That(viewModel.Title, Is.EqualTo(AppResources.BankAccountFormCreating));

		viewModel.GlobalID = Guid.NewGuid();

		Assert.That(viewModel.Title, Is.EqualTo(AppResources.BankAccountFormUpdating));
	}

	[Test]
	public async Task ReloadsOnlyWhenTheLanguageChanges() {
		var original = CultureInfo.CurrentUICulture;
		viewModel.RefreshLanguage();
		Assert.That(enterprises.Loads, Is.EqualTo(1));

		try {
			CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(original.Name == "fa" ? "en" : "fa");
			viewModel.RefreshLanguage();
			await viewModel.Initialization;
			Assert.That(enterprises.Loads, Is.EqualTo(2));
		} finally {
			CultureInfo.CurrentUICulture = original;
		}
	}

	[Test]
	public void FiltersEnterprisesByName() {
		viewModel.BankEnterprises = [
			new BankEnterprisePublicPortable { Name = "Mellat" },
			new BankEnterprisePublicPortable { Name = "Parsian" },
		];

		Assert.That(Names(), Is.EqualTo(new[] { "Mellat", "Parsian" }));

		viewModel.BankEnterprisesQuery = "mel";
		Assert.That(Names(), Is.EqualTo(new[] { "Mellat" }));

		viewModel.BankEnterprisesQuery = "   ";
		Assert.That(Names(), Is.EqualTo(new[] { "Mellat", "Parsian" }));

		viewModel.BankEnterprisesQuery = "zzz";
		Assert.That(Names(), Is.Empty);
	}

	[Test]
	public async Task SubmitRequiresABank() {
		viewModel.IbanValue = ValidIban;
		viewModel.CurrencyValue = Currency("IRR");

		await viewModel.SubmitFormCommand.ExecuteAsync(null);

		Assert.That(viewModel.BankEnterpriseError, Is.EqualTo(AppResources.BankAccountFormBankNeeded));
		Assert.That(client.BankAccountPosts, Is.Zero);
	}

	[Test]
	public async Task SubmitRequiresASupportedIban() {
		viewModel.BankEnterprise = new BankEnterprisePublicPortable { Name = "Mellat", GlobalID = Guid.NewGuid() };
		viewModel.IbanValue = "not-an-iban";
		viewModel.CurrencyValue = Currency("IRR");

		await viewModel.SubmitFormCommand.ExecuteAsync(null);

		Assert.That(viewModel.IbanError, Is.EqualTo(AppResources.BankAccountFormIbanUnsupported));
		Assert.That(viewModel.CurrencyError, Is.Empty);
		Assert.That(viewModel.BankEnterpriseError, Is.Empty);
		Assert.That(client.BankAccountPosts, Is.Zero);
	}

	[Test]
	public async Task SubmitRequiresAKnownCurrency() {
		viewModel.BankEnterprise = new BankEnterprisePublicPortable { Name = "Mellat", GlobalID = Guid.NewGuid() };
		viewModel.IbanValue = ValidIban;

		await viewModel.SubmitFormCommand.ExecuteAsync(null);

		Assert.That(viewModel.CurrencyError, Is.EqualTo(AppResources.BankAccountFormCurrencyUnsupported));
		Assert.That(viewModel.IbanError, Is.Empty);
		Assert.That(client.BankAccountPosts, Is.Zero);
	}

	[Test]
	public async Task SubmitReportsEveryInvalidField() {
		viewModel.IbanValue = "bad";

		await viewModel.SubmitFormCommand.ExecuteAsync(null);

		Assert.That(viewModel.BankEnterpriseError, Is.EqualTo(AppResources.BankAccountFormBankNeeded));
		Assert.That(viewModel.IbanError, Is.EqualTo(AppResources.BankAccountFormIbanUnsupported));
		Assert.That(viewModel.CurrencyError, Is.EqualTo(AppResources.BankAccountFormCurrencyUnsupported));
		Assert.That(client.BankAccountPosts, Is.Zero);
	}

	private string[] Names() => viewModel.FilteredBankEnterprises.Select(enterprise => enterprise.Name).ToArray();

	private static CurrencyPublicPortable Currency(string key) => new() { Key = key };

	private sealed class Nowhere : IAppNavigator
	{
		public Task GoToAsync(string route) => Task.CompletedTask;
	}

	private sealed class SavedAccounts : IBankAccountContract
	{
		public Task SaveAsync(BankAccountEntity entity, CancellationToken cancellationToken = default) => Task.CompletedTask;

		public Task<IReadOnlyList<BankAccountEntity>> ListAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<BankAccountEntity>>([]);
	}

	private sealed class CurrencySource : ICurrencyContract
	{
		public Task<IEnumerable<CurrencyPublicPortable>> ListAsync(CancellationToken cancellationToken = default) {
			return Task.FromResult<IEnumerable<CurrencyPublicPortable>>([]);
		}

		public async IAsyncEnumerable<IEnumerable<CurrencyPublicPortable>> WatchAsync([EnumeratorCancellation] CancellationToken cancellationToken = default) {
			yield return [];
			await Task.CompletedTask;
		}
	}

	private sealed class EnterpriseSource : IBankEnterpriseContract
	{
		public int Loads { get; private set; }

		public Task<IEnumerable<BankEnterprisePublicPortable>> ListAsync(CancellationToken cancellationToken = default) {
			return Task.FromResult<IEnumerable<BankEnterprisePublicPortable>>([]);
		}

		public async IAsyncEnumerable<IEnumerable<BankEnterprisePublicPortable>> WatchAsync([EnumeratorCancellation] CancellationToken cancellationToken = default) {
			Loads++;
			yield return [];
			await Task.CompletedTask;
		}
	}
}
