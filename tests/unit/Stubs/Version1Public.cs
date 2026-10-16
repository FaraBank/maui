namespace FaraBank.Api.Version1Public;

public class Client
{
	public int BankAccountPosts { get; private set; }

	public int EnterpriseReads { get; private set; }

	public Task<BankAccountOwnerPortable> BankAccountsPOSTAsync(string clientId, BankAccountOwnerInput body, CancellationToken cancellationToken = default) {
		BankAccountPosts++;
		throw new InvalidOperationException("Bank account API was called.");
	}

	public Task<ICollection<BankEnterprisePublicPortable>> BankEnterprisesAsync(string clientId, CancellationToken cancellationToken) {
		EnterpriseReads++;
		return Task.FromResult<ICollection<BankEnterprisePublicPortable>>([]);
	}
}

public class BankAccountOwnerInput
{
	public Guid BankEnterpriseGlobalID { get; set; }

	public string? Iban { get; set; }

	public Currency Currency { get; set; }

	public string? Name { get; set; }

	public string? Number { get; set; }
}

public class BankAccountOwnerPortable
{
	public Guid GlobalID { get; set; }

	public bool SyncForced { get; set; }

	public Currency Currency { get; set; }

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
}

public enum Currency
{
	IRR,
	USD,
	EUR,
	GBP,
}

public class LoggedInUser;
