using FaraBank.Api.Version1Public;

namespace FaraBank.NETClient.Modules.Currency;

public sealed class CurrencyChoice(CurrencyPublicPortable currency)
{
	public CurrencyPublicPortable Currency { get; } = currency;

	public string Label => Currency.Label;
}