using FaraBank.NETClient.Library.Primitives;
using System.Globalization;
using System.Text;

namespace FaraBank.NETClient.Library.Controls;

public static class IbanMask
{
	public const string Pattern = "XX1234-5678-9012-3456-7890-1234";

	private const int BodyLength = 26;

	public static (string Text, int Cursor, string Remainder) Apply(string? previous, string? current, int cursor) {
		current = Head(current);
		if (Inserted(previous, current).Length > 1
			&& (TryFind(Inserted(previous, current), out var formatted) || TryFind(current, out formatted))) {
			return Finish(formatted, formatted.Length);
		}

		var source = WithoutDeletedHyphen(previous, current, cursor);
		var plain = Collect(source.Text, slots: true, BodyLength);
		formatted = Group(plain);
		var caret = source.Cursor >= source.Text.Length
			? formatted.Length
			: Place(formatted, Collect(source.Text[..source.Cursor], slots: true, BodyLength).Length);
		return Finish(formatted, caret);
	}

	private static (string Text, int Cursor, string Remainder) Finish(string formatted, int cursor) {
		return (formatted, Math.Clamp(cursor, 0, formatted.Length), Suffix(formatted));
	}

	private static string Suffix(string formatted) {
		if (formatted.Length == 0 || formatted.Length >= Pattern.Length) {
			return string.Empty;
		}

		return Pattern[formatted.Length..];
	}

	private static bool TryFind(string? text, out string formatted) {
		var compact = Collect(text, slots: false, int.MaxValue);
		var last = compact.Length - BodyLength;
		for (var start = 0; start <= last; start++) {
			if (!char.IsAsciiLetter(compact[start]) || !char.IsAsciiLetter(compact[start + 1])) {
				continue;
			}

			var window = compact.Substring(start, BodyLength);
			if (!DigitsOnly(window) || Iban.TryParse(window) is null) {
				continue;
			}

			formatted = Group(window);
			return true;
		}

		formatted = string.Empty;
		return false;
	}

	private static bool DigitsOnly(string window) {
		for (var index = 2; index < window.Length; index++) {
			if (!char.IsAsciiDigit(window[index])) {
				return false;
			}
		}

		return true;
	}

	private static (string Text, int Cursor) WithoutDeletedHyphen(string? previous, string current, int cursor) {
		var old = previous ?? string.Empty;
		cursor = Math.Clamp(cursor, 0, current.Length);
		if (old.Length != current.Length + 1) {
			return (current, cursor);
		}

		var index = 0;
		while (index < current.Length && old[index] == current[index]) {
			index++;
		}

		if (index >= old.Length || old[index] != '-' || old[(index + 1)..] != current[index..]) {
			return (current, cursor);
		}

		var cut = index - 1;
		while (cut >= 0 && old[cut] == '-') {
			cut--;
		}

		if (cut < 0) {
			return (current, cursor);
		}

		return (old.Remove(cut, 1), Math.Min(cut, old.Length - 1));
	}

	private static string Inserted(string? previous, string current) {
		var old = previous ?? string.Empty;
		var prefix = 0;
		var prefixLimit = Math.Min(old.Length, current.Length);
		while (prefix < prefixLimit && old[prefix] == current[prefix]) {
			prefix++;
		}

		var oldEnd = old.Length;
		var newEnd = current.Length;
		while (oldEnd > prefix && newEnd > prefix && old[oldEnd - 1] == current[newEnd - 1]) {
			oldEnd--;
			newEnd--;
		}

		return current[prefix..newEnd];
	}

	private static string Collect(string? text, bool slots, int limit) {
		var builder = new StringBuilder();
		foreach (var character in Normalize(Head(text))) {
			if (builder.Length >= limit) {
				break;
			}

			var letter = char.IsAsciiLetter(character);
			var digit = char.IsAsciiDigit(character);
			if (!letter && !digit) {
				continue;
			}

			if (slots && builder.Length < 2 && !letter) {
				continue;
			}

			if (slots && builder.Length >= 2 && !digit) {
				continue;
			}

			builder.Append(letter ? char.ToUpperInvariant(character) : character);
		}

		return builder.ToString();
	}

	private static string Group(string raw) {
		if (raw.Length == 0) {
			return string.Empty;
		}

		var grouped = new StringBuilder(raw.Length + 5);
		for (var index = 0; index < raw.Length; index++) {
			if (index is 6 or 10 or 14 or 18 or 22) {
				grouped.Append('-');
			}

			grouped.Append(raw[index]);
		}

		if (raw.Length is 6 or 10 or 14 or 18 or 22) {
			grouped.Append('-');
		}

		return grouped.ToString();
	}

	private static int Place(string formatted, int kept) {
		if (kept <= 0) {
			return 0;
		}

		var seen = 0;
		for (var index = 0; index < formatted.Length; index++) {
			if (formatted[index] == '-') {
				continue;
			}

			seen++;
			if (seen != kept) {
				continue;
			}

			var next = index + 1;
			return next < formatted.Length && formatted[next] == '-' ? next + 1 : next;
		}

		return formatted.Length;
	}

	private static string Normalize(string? text) {
		if (string.IsNullOrEmpty(text)) {
			return string.Empty;
		}

		var builder = new StringBuilder(text.Length);
		foreach (var character in text) {
			builder.Append(NormalizeDigit(character));
		}

		return builder.ToString();
	}

	private static char NormalizeDigit(char character) {
		if (char.GetUnicodeCategory(character) != UnicodeCategory.DecimalDigitNumber) {
			return character;
		}

		var value = char.GetNumericValue(character);
		if (value is < 0 or > 9) {
			return character;
		}

		return (char)('0' + (int)value);
	}

	private static string Head(string? text) {
		if (string.IsNullOrEmpty(text)) {
			return string.Empty;
		}

		return text.Length <= 256 ? text : text[..256];
	}
}