namespace FaraBank.NETClient.Library.Configs;

public static class AcceptLanguageHeader
{
	public const string Name = "Accept-Language";

	public const string Default = "en-US";

	public static void Apply(HttpRequestMessage request, string? language) {
		var value = string.IsNullOrWhiteSpace(language) ? Default : language.Trim();
		request.Headers.Remove(Name);
		request.Headers.TryAddWithoutValidation(Name, value);
	}
}