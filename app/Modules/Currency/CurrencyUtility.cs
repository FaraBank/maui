using FaraBank.Api.Version1Public;

namespace FaraBank.NETClient.Modules.Currency;

public static class CurrencyUtility
{
	extension(CurrencyEntity currency)
	{
		public CurrencyPublicPortable Portable() => new() {
			GlobalID = currency.GlobalID,
			Name = currency.Name,
			Symbol = currency.Symbol,
			Key = currency.Key,
			OrderIndex = currency.OrderIndex,
		};
	}
}