namespace FaraBank.NETClient.Library.Configs;

// A language the app supports. The label is written in the language itself, so it is never translated.
public sealed record AppLanguage(string Tag, string Label)
{
	public static readonly AppLanguage English = new("en-US", "English");

	public static readonly AppLanguage Persian = new("fa-IR", "فارسی");

	public string Code => CodeOf(Tag);

	// The language decides, not the region, so "fa" and "fa-AF" are both Persian.
	public static AppLanguage? FromTag(string? tag) {
		var code = CodeOf(tag);
		return new[] { English, Persian }.FirstOrDefault(language => language.Code == code);
	}

	private static string CodeOf(string? tag) => (tag ?? string.Empty).Replace('_', '-').Split('-')[0].ToLowerInvariant();
}