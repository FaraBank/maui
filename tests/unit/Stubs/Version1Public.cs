using FaraBank.NETClient.Library.Api;

namespace FaraBank.Api.Version1Public;

public class Client : IVersion1PublicClient
{
	public int BankAccountPosts { get; private set; }

	public int EnterpriseReads { get; private set; }

	public int CurrencyReads { get; private set; }

	public Task<BankAccountPublicPortable> BankAccountsPOSTAsync(string clientId, BankAccountPublicInput body, CancellationToken cancellationToken = default) {
		BankAccountPosts++;
		throw new InvalidOperationException("Bank account API was called.");
	}

	public Task<ICollection<BankEnterprisePublicPortable>> BankEnterprisesAsync(string clientId, CancellationToken cancellationToken) {
		EnterpriseReads++;
		return Task.FromResult<ICollection<BankEnterprisePublicPortable>>([]);
	}

	public Task<ICollection<CurrencyPublicPortable>> CurrenciesAsync(string clientId, CancellationToken cancellationToken) {
		CurrencyReads++;
		return Task.FromResult<ICollection<CurrencyPublicPortable>>([]);
	}
}
