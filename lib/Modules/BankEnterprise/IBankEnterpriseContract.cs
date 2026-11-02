using FaraBank.Api.Version1Public;

namespace FaraBank.NETClient.Library.Modules.BankEnterprise;

public interface IBankEnterpriseContract
{
	Task<IEnumerable<BankEnterprisePublicPortable>> ListAsync(CancellationToken cancellationToken = default);

	IAsyncEnumerable<IEnumerable<BankEnterprisePublicPortable>> WatchAsync(CancellationToken cancellationToken = default);
}