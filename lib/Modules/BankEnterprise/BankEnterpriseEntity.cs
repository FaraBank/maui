using NodaTime;

namespace FaraBank.NETClient.Library.Modules.BankEnterprise;

public class BankEnterpriseEntity
{
	public long Id { get; set; }

	public Guid GlobalID { get; set; }

	public int OrderIndex { get; set; }

	public string Name { get; set; } = string.Empty;

	public string Bic { get; set; } = string.Empty;

	public string? Logo { get; set; }

	public Instant Created { get; set; }

	public Instant Updated { get; set; }
}