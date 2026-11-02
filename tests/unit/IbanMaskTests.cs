using FaraBank.NETClient.Library.Controls;
using System.Text;

namespace FaraBank.NETClient.Tests;

public sealed class IbanMaskTests
{
	private const string Digits = "820540102680020817909002";

	private const string Grouped = "IR8205-4010-2680-0208-1790-9002";

	[Test]
	public void InsertsHyphensWhileTyping() {
		var edit = IbanMask.Apply("IR820", "IR8205", 6);

		Assert.That(edit.Text, Is.EqualTo("IR8205-"));
		Assert.That(edit.Cursor, Is.EqualTo(7));
		Assert.That(edit.Remainder, Is.EqualTo("5678-9012-3456-7890-1234"));
	}

	[Test]
	public void ShowsTheUntypedTailAfterTheFirstCharacter() {
		var edit = IbanMask.Apply(string.Empty, "i", 1);

		Assert.That(edit.Text, Is.EqualTo("I"));
		Assert.That(edit.Remainder, Is.EqualTo("X1234-5678-9012-3456-7890-1234"));
		Assert.That(IbanMask.Apply(null, string.Empty, 0).Remainder, Is.Empty);
	}

	[Test]
	public void FormatsACompleteValueAndClearsTheTail() {
		var edit = IbanMask.Apply(null, "ir" + Digits, Digits.Length + 2);

		Assert.That(edit.Text, Is.EqualTo(Grouped));
		Assert.That(edit.Remainder, Is.Empty);
		Assert.That(edit.Cursor, Is.EqualTo(Grouped.Length));
	}

	[TestCase("\u06F0")]
	[TestCase("\u0660")]
	[TestCase("\u0966")]
	[TestCase("\uFF10")]
	public void ConvertsNonEnglishDigits(string zero) {
		var edit = IbanMask.Apply(string.Empty, "IR" + Local(Digits, zero[0]), Digits.Length + 2);

		Assert.That(edit.Text, Is.EqualTo(Grouped));
	}

	[Test]
	public void PastesAValidIbanInStandardGroups() {
		var pasted = "ir82 0540 1026 8002 0817 9090 02";

		var edit = IbanMask.Apply("NO", "NO" + pasted, pasted.Length + 2);

		Assert.That(edit.Text, Is.EqualTo(Grouped));
		Assert.That(edit.Cursor, Is.EqualTo(Grouped.Length));
	}

	[Test]
	public void PastesALabeledIban() {
		var edit = IbanMask.Apply(string.Empty, "IBAN: IR82-0540-1026-8002-0817-9090-02", 42);

		Assert.That(edit.Text, Is.EqualTo(Grouped));
	}

	[Test]
	public void KeepsAnInvalidPasteEditable() {
		var edit = IbanMask.Apply(string.Empty, "not-an-iban", 11);

		Assert.That(edit.Text, Is.EqualTo("NO"));
		Assert.That(edit.Remainder, Is.EqualTo(IbanMask.Pattern[2..]));
		Assert.That(IbanMask.Apply("IR82O540", "IR82O5401", 9).Text, Is.EqualTo("IR8254-01"));
	}

	[Test]
	public void IgnoresADigitInTheCountryCodeAndALetterInTheNumber() {
		Assert.That(IbanMask.Apply(string.Empty, "8", 1).Text, Is.Empty);
		Assert.That(IbanMask.Apply("IR", "IRA", 3).Text, Is.EqualTo("IR"));
	}

	[Test]
	public void BackspaceOnAHyphenDeletesThePrecedingDigit() {
		var edit = IbanMask.Apply("IR8205-4010", "IR82054010", 6);

		Assert.That(edit.Text, Is.EqualTo("IR8204-010"));
		Assert.That(edit.Cursor, Is.EqualTo(5));
	}

	[Test]
	public void KeepsTheCaretWhenADigitIsInsertedInTheMiddle() {
		var edit = IbanMask.Apply("IR8205-40", "IR98205-40", 3);

		Assert.That(edit.Text, Is.EqualTo("IR9820-540"));
		Assert.That(edit.Cursor, Is.EqualTo(3));
	}

	[Test]
	public void DropsDigitsBeyondThePattern() {
		var edit = IbanMask.Apply(Grouped, Grouped + "99", Grouped.Length + 2);

		Assert.That(edit.Text, Is.EqualTo(Grouped));
	}

	private static string Local(string digits, char zero) {
		var builder = new StringBuilder(digits.Length);
		foreach (var character in digits) {
			builder.Append((char)(zero + (character - '0')));
		}

		return builder.ToString();
	}
}