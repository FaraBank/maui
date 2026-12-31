using FaraBank.NETClient.Library.Resources.Strings;
using System.Collections;
using System.Globalization;
using System.Resources;

namespace FaraBank.NETClient.Tests;

public sealed class AppResourcesTests
{
	[Test]
	public void PersianTranslatesEveryString() {
		var persian = Strings(CultureInfo.GetCultureInfo("fa"));
		var missing = Strings(CultureInfo.InvariantCulture).Keys
			.Where(key => !string.IsNullOrWhiteSpace(key) && string.IsNullOrWhiteSpace(persian.GetValueOrDefault(key)));

		Assert.That(missing, Is.Empty);
	}

	[TestCase("en", "LeftToRight")]
	[TestCase("fa", "RightToLeft")]
	[TestCase("fa-IR", "RightToLeft")]
	public void PageDirectionFollowsTheLanguage(string culture, string direction) {
		Assert.That(AppResources.ResourceManager.GetString(nameof(AppResources.PageDirection), CultureInfo.GetCultureInfo(culture)), Is.EqualTo(direction));
	}

	private static Dictionary<string, string?> Strings(CultureInfo culture) {
		ResourceSet resources = AppResources.ResourceManager.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!;
		return resources.Cast<DictionaryEntry>().ToDictionary(entry => (string)entry.Key, entry => entry.Value as string);
	}
}
