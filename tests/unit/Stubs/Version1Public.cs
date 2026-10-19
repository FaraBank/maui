namespace FaraBank.Api.Version1Public;

public class Client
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

public class BankAccountPublicInput
{
	public Guid BankEnterpriseGlobalID { get; set; }

	public string? Iban { get; set; }

	public string? Currency { get; set; }

	public string? Name { get; set; }

	public string? Number { get; set; }
}

public class BankAccountPublicPortable
{
	public Guid GlobalID { get; set; }

	public bool SyncForced { get; set; }

	public string Currency { get; set; } = string.Empty;

	public string? Name { get; set; }

	public double BalanceSigned { get; set; }

	public double BalanceAbsolute { get; set; }

	public string? Number { get; set; }

	public string? Iban { get; set; }

	public string? CustomerID { get; set; }

	public string? Comment { get; set; }
}

public class BankEnterprisePublicPortable
{
	public Guid GlobalID { get; set; }

	public string Name { get; set; } = string.Empty;

	public string Bic { get; set; } = string.Empty;

	public string? Logo { get; set; }

	public int OrderIndex { get; set; }
}

public class CurrencyPublicPortable
{
	public Guid GlobalID { get; set; }

	public string Name { get; set; } = string.Empty;

	public string Key { get; set; } = string.Empty;

	public string Symbol { get; set; } = string.Empty;

	public int OrderIndex { get; set; }
}

public class LoggedInUser;
