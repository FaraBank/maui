using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Library.Modules.Currency;

namespace FaraBank.NETClient.Tests;

public sealed class CurrencyLabelTests
{
	[Test]
	public void JoinsFlagKeyNameAndSymbol() {
		var currency = new CurrencyPublicPortable {
			Flag = "🇪🇺",
			Key = "EUR",
			Name = "Euro",
			Symbol = "€",
		};

		Assert.That(currency.Label, Is.EqualTo("🇪🇺 EUR Euro €"));
	}

	[Test]
	public void SkipsBlankParts() {
		var currency = new CurrencyPublicPortable {
			Flag = " ",
			Key = "IRR",
			Name = null!,
			Symbol = string.Empty,
		};

		Assert.That(currency.Label, Is.EqualTo("IRR"));
	}
}
