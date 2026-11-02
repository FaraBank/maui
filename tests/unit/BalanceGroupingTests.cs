using System.Globalization;
using FaraBank.NETClient.Library.Modules.BankAccount.Form;

namespace FaraBank.NETClient.Tests;

public sealed class BalanceGroupingTests
{
	private CultureInfo original = null!;

	[SetUp]
	public void SetUp() => original = CultureInfo.CurrentCulture;

	[TearDown]
	public void TearDown() => CultureInfo.CurrentCulture = original;

	[TestCase(null, "")]
	[TestCase("", "")]
	[TestCase("000", "0")]
	[TestCase("00012", "12")]
	[TestCase("1234567", "1,234,567")]
	[TestCase("1234567.89", "1,234,567.89")]
	[TestCase(".5", "0.5")]
	[TestCase(".", "0.")]
	[TestCase("1.00", "1.00")]
	[TestCase("1.2.3", "1.23")]
	[TestCase("1,234.50", "1,234.50")]
	public void FormatsDigits(string? text, string expected) {
		CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

		Assert.That(BalanceGrouping.Format(text), Is.EqualTo(expected));
	}

	[Test]
	public void NormalizesPersianAndArabicDigits() {
		Assert.That(BalanceGrouping.Format("\u06F1\u06F2\u06F3\u06F4"), Is.EqualTo("1,234"));
		Assert.That(BalanceGrouping.Format("\u0661\u0662\u0663\u0664"), Is.EqualTo("1,234"));
		Assert.That(BalanceGrouping.Format("1\u066B25"), Is.EqualTo("1.25"));
	}

	[Test]
	public void TreatsCommaAsThousandsSeparator() {
		CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

		Assert.That(BalanceGrouping.Format("1,25"), Is.EqualTo("125"));
		Assert.That(BalanceGrouping.Format("1.25"), Is.EqualTo("1.25"));
		Assert.That(BalanceGrouping.Format("1234"), Is.EqualTo("1,234"));
	}

	[Test]
	public void AcceptsTheCultureDecimalSeparator() {
		var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
		culture.NumberFormat.NumberDecimalSeparator = "/";
		CultureInfo.CurrentCulture = culture;

		Assert.That(BalanceGrouping.Format("1/25"), Is.EqualTo("1.25"));
	}

	[Test]
	public void ReturnsTheOriginalTextWhenTheIntegerDoesNotFit() {
		var text = new string('9', 40);

		Assert.That(BalanceGrouping.Format(text), Is.EqualTo(text));
	}

	[Test]
	public void MovesTheCaretToTheEndWhenADigitIsAppended() {
		Assert.That(BalanceGrouping.Cursor("999", "9999", "9,999", 4), Is.EqualTo(5));
		Assert.That(BalanceGrouping.Cursor(null, "1", "1", 1), Is.EqualTo(1));
	}

	[Test]
	public void KeepsTheCaretOnTheSameDigitWhenEditingInTheMiddle() {
		Assert.That(BalanceGrouping.Cursor("1234", "12534", "12,534", 3), Is.EqualTo(4));
	}

	[Test]
	public void MovesTheCaretToTheEndWhenItIsPastTheText() {
		Assert.That(BalanceGrouping.Cursor("12", "12", "12", 5), Is.EqualTo(2));
		Assert.That(BalanceGrouping.Cursor("1234", "1234", "1,234", 0), Is.EqualTo(0));
	}
}
