using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Library.Modules.BankEnterprise;
using System.Runtime.CompilerServices;

namespace FaraBank.NETClient.Application.Modules.BankEnterprise;

public sealed class UiTestBankEnterpriseService : IBankEnterpriseContract
{
	private static readonly IReadOnlyList<BankEnterprisePublicPortable> Items = [
		new() { GlobalID = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1"), Name = "Mellat", Bic = "BKMTIRTH" },
		new() { GlobalID = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2"), Name = "Parsian", Bic = "BKBPIRTH" },
	];

	public Task<IEnumerable<BankEnterprisePublicPortable>> ListAsync(CancellationToken cancellationToken = default) {
		return Task.FromResult<IEnumerable<BankEnterprisePublicPortable>>(Items);
	}

	public async IAsyncEnumerable<IEnumerable<BankEnterprisePublicPortable>> WatchAsync([EnumeratorCancellation] CancellationToken cancellationToken = default) {
		yield return Items;
		await Task.CompletedTask;
	}
}