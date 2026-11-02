using NodaTime;

namespace FaraBank.NETClient.Library.Modules.Currency;

public class CurrencyEntity
{
	public long Id { get; set; }

	public Guid GlobalID { get; set; }

	public string Name { get; set; } = string.Empty;

	public string Flag { get; set; } = string.Empty;

	public string Key { get; set; } = string.Empty;

	public string Symbol { get; set; } = string.Empty;

	public int OrderIndex { get; set; }

	public Instant Created { get; set; }

	public Instant Updated { get; set; }
}