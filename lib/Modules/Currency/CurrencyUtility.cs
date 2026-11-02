using FaraBank.Api.Version1Public;

namespace FaraBank.NETClient.Library.Modules.Currency;

public static class CurrencyUtility
{
	extension(CurrencyEntity currency)
	{
		public CurrencyPublicPortable Portable() => new() {
			GlobalID = currency.GlobalID,
			Flag = currency.Flag,
			Name = currency.Name,
			Symbol = currency.Symbol,
			Key = currency.Key,
			OrderIndex = currency.OrderIndex,
		};
	}

	extension(CurrencyPublicPortable currency)
	{
		public string Label => string.Join(' ', new[] { currency.Flag, currency.Key, currency.Name, currency.Symbol }.Where(part => !string.IsNullOrWhiteSpace(part)));
	}
}