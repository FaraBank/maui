using NodaTime;

namespace FaraBank.NETClient.Library.Modules.BankAccount;

public class BankAccountEntity
{
	public long Id { get; set; }

	public Guid GlobalID { get; set; }

	public bool SyncForced { get; set; }

	public Instant Created { get; set; }

	public Instant Updated { get; set; }

	public string Currency { get; set; } = string.Empty;

	public string? HelperName { get; set; }

	public string? HolderName { get; set; }

	public decimal BalanceSigned { get; set; }

	public decimal BalanceAbsolute { get; set; }

	public Instant? BalanceLastUpdate { get; set; }

	public string? Number { get; set; }

	public string Iban { get; set; } = string.Empty;

	public string? CustomerID { get; set; }

	public string? Comment { get; set; }

	public Guid BankEnterpriseGlobalID { get; set; }

	public string? BankName { get; set; }

	public string? BankBic { get; set; }

	public string? BankLogo { get; set; }
}