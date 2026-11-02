using FaraBank.Api.Version1Public;

namespace FaraBank.NETClient.Library.Modules.Currency;

public interface ICurrencyContract
{
	Task<IEnumerable<CurrencyPublicPortable>> ListAsync(CancellationToken cancellationToken = default);

	IAsyncEnumerable<IEnumerable<CurrencyPublicPortable>> WatchAsync(CancellationToken cancellationToken = default);
}