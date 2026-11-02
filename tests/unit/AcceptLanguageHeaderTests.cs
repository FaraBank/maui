using FaraBank.NETClient.Library.Configs;

namespace FaraBank.NETClient.Tests;

public sealed class AcceptLanguageHeaderTests
{
	[Test]
	public void DefaultsToEnglishUnitedStates() {
		using var request = new HttpRequestMessage();

		AcceptLanguageHeader.Apply(request, null);
		AcceptLanguageHeader.Apply(request, "  ");

		Assert.That(request.Headers.GetValues(AcceptLanguageHeader.Name), Is.EqualTo(new[] { AcceptLanguageHeader.Default }));
	}

	[Test]
	public void SendsTheConfiguredLanguage() {
		using var request = new HttpRequestMessage();
		request.Headers.TryAddWithoutValidation(AcceptLanguageHeader.Name, "fr-FR");

		AcceptLanguageHeader.Apply(request, " fa-IR ");

		Assert.That(request.Headers.GetValues(AcceptLanguageHeader.Name), Is.EqualTo(new[] { "fa-IR" }));
	}

	[Test]
	public void ApiConfigDefaultsLanguage() {
		Assert.That(new ApiConfig("client").Language, Is.EqualTo(AcceptLanguageHeader.Default));
	}
}
