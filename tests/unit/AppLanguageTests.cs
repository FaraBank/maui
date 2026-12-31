using FaraBank.NETClient.Library.Configs;

namespace FaraBank.NETClient.Tests;

public sealed class AppLanguageTests
{
	[TestCase("fa", "fa-IR")]
	[TestCase("fa-AF", "fa-IR")]
	[TestCase("FA_IR", "fa-IR")]
	[TestCase("en-GB", "en-US")]
	public void TheLanguageDecidesNotTheRegion(string tag, string expected) {
		Assert.That(AppLanguage.FromTag(tag)?.Tag, Is.EqualTo(expected));
	}

	[TestCase(null)]
	[TestCase("")]
	[TestCase("de-DE")]
	[TestCase("fan")]
	public void UnsupportedLanguagesAreUnknown(string? tag) {
		Assert.That(AppLanguage.FromTag(tag), Is.Null);
	}
}
