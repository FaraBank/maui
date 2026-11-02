using FaraBank.Api.Version1Public;

namespace FaraBank.NETClient.Library.Api;

public interface IVersion1PublicClient
{
	Task<BankAccountPublicPortable> BankAccountsPOSTAsync(string clientId, BankAccountPublicInput body, CancellationToken cancellationToken = default);

	Task<ICollection<BankEnterprisePublicPortable>> BankEnterprisesAsync(string clientId, CancellationToken cancellationToken);

	Task<ICollection<CurrencyPublicPortable>> CurrenciesAsync(string clientId, CancellationToken cancellationToken);
}