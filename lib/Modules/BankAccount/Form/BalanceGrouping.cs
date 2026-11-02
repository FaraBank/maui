using System.Globalization;
using System.Text;

namespace FaraBank.NETClient.Library.Modules.BankAccount.Form;

public static class BalanceGrouping
{
	public static string Format(string? text) {
		var decimalSeparator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
		var integer = new StringBuilder();
		var fraction = new StringBuilder();
		var sawDecimal = false;
		foreach (var character in text ?? string.Empty) {
			var digit = NormalizeDigit(character);
			if (digit is >= '0' and <= '9') {
				if (sawDecimal) {
					fraction.Append(digit);
				} else {
					integer.Append(digit);
				}
			} else if (!sawDecimal && IsDecimal(character, decimalSeparator)) {
				sawDecimal = true;
			}
		}

		if (integer.Length == 0 && !sawDecimal) {
			return string.Empty;
		}

		var digits = integer.ToString().TrimStart('0');
		if (digits.Length == 0) {
			digits = "0";
		}

		if (!decimal.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number)) {
			return text ?? string.Empty;
		}

		var grouped = number.ToString("#,##0", CultureInfo.InvariantCulture);
		return sawDecimal ? grouped + "." + fraction : grouped;
	}

	public static int Cursor(string? previous, string current, string formatted, int cursor) {
		var oldDigits = Digits(previous);
		var newDigits = Digits(current);
		var appended = newDigits.Length > oldDigits.Length && newDigits.StartsWith(oldDigits, StringComparison.Ordinal);
		if (appended || cursor >= current.Length) {
			return formatted.Length;
		}

		return Place(formatted, Count(current, Math.Clamp(cursor, 0, current.Length)));
	}

	private static bool IsDecimal(char character, string decimalSeparator) {
		if (character is '.' or '\u066B') {
			return true;
		}

		if (character == ',') {
			return false;
		}

		return decimalSeparator.Contains(character);
	}

	private static string Digits(string? text) {
		if (string.IsNullOrEmpty(text)) {
			return string.Empty;
		}

		var decimalSeparator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
		var result = new StringBuilder();
		var sawDecimal = false;
		foreach (var character in text) {
			var digit = NormalizeDigit(character);
			if (digit is >= '0' and <= '9') {
				result.Append(digit);
			} else if (!sawDecimal && IsDecimal(character, decimalSeparator)) {
				sawDecimal = true;
				result.Append('.');
			}
		}

		return result.ToString();
	}

	private static int Count(string text, int length) {
		if (length <= 0) {
			return 0;
		}

		var decimalSeparator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
		var end = Math.Min(length, text.Length);
		var count = 0;
		var sawDecimal = false;
		for (var index = 0; index < end; index++) {
			var digit = NormalizeDigit(text[index]);
			if (digit is >= '0' and <= '9') {
				count++;
			} else if (!sawDecimal && IsDecimal(text[index], decimalSeparator)) {
				sawDecimal = true;
				count++;
			}
		}

		return count;
	}

	private static int Place(string text, int significant) {
		if (significant <= 0) {
			return 0;
		}

		var seen = 0;
		for (var index = 0; index < text.Length; index++) {
			var digit = NormalizeDigit(text[index]);
			if (digit is >= '0' and <= '9' || text[index] == '.') {
				seen++;
				if (seen == significant) {
					return index + 1;
				}
			}
		}

		return text.Length;
	}

	private static char NormalizeDigit(char character) {
		if (character is >= '\u0660' and <= '\u0669') {
			return (char)('0' + character - '\u0660');
		}

		if (character is >= '\u06F0' and <= '\u06F9') {
			return (char)('0' + character - '\u06F0');
		}

		return character;
	}
}