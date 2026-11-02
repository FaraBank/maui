using FaraBank.NETClient.Library.Primitives;

namespace FaraBank.NETClient.Tests;

public sealed class IbanTests
{
	private const string Digits = "820540102680020817909002";

	[Test]
	public void ParsesGroupedIban() {
		var iban = Iban.TryParse("IR82 0540 1026 8002 0817 9090 02");

		Assert.That(iban, Is.Not.Null);
		Assert.That(iban!.Code, Is.EqualTo("IR"));
		Assert.That(iban.Number, Is.EqualTo(Digits));
		Assert.That(iban.Value, Is.EqualTo("IR" + Digits));
	}

	[Test]
	public void ParsesDashesAndLowercaseCountryCode() {
		var iban = Iban.TryParse("ir82-0540-1026-8002-0817-9090-02");

		Assert.That(iban, Is.Not.Null);
		Assert.That(iban!.Code, Is.EqualTo("ir"));
		Assert.That(iban.Number, Is.EqualTo(Digits));
		Assert.That(iban.Value, Is.EqualTo("ir" + Digits));
	}

	[TestCase("\u06F0")]
	[TestCase("\u0660")]
	public void KeepsNonAsciiDigits(string zero) {
		var number = string.Create(24, zero[0], static (span, digit) => {
			for (var index = 0; index < span.Length; index++) {
				span[index] = (char)(digit + (index % 10));
			}
		});

		var iban = Iban.TryParse("IR" + number);

		Assert.That(iban, Is.Not.Null);
		Assert.That(iban!.Code, Is.EqualTo("IR"));
		Assert.That(iban.Number, Is.EqualTo(number));
	}

	[TestCase(null)]
	[TestCase("")]
	[TestCase(" ")]
	[TestCase("I")]
	[TestCase("IR")]
	[TestCase("IR123")]
	[TestCase("IR82O540102680020817909002")]
	public void RejectsUnusableValues(string? value) {
		Assert.That(Iban.TryParse(value), Is.Null);
	}

	[Test]
	public void RejectsWhenCountryCodeIsNotTheFirstTwoCharacters() {
		Assert.That(Iban.TryParse(" IR" + Digits), Is.Null);
	}

	[Test]
	public void RejectsTooManyDigits() {
		Assert.That(Iban.TryParse("IR" + Digits + "1"), Is.Null);
	}
}
