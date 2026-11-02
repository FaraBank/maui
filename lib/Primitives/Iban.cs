using No1.Commons.Extensions;
using System.Text.RegularExpressions;

namespace FaraBank.NETClient.Library.Primitives;

public sealed partial class Iban
{
	private Iban(string code, string numbers) {
		this.Code = code;
		this.Number = numbers;
	}

	public string Code { get; }

	public string Number { get; }

	public string Value => Code + Number;

	public static Iban? TryParse(string? value) {
		if (value is not { Length: >= 2 } || value.IsUseless()) {
			return null;
		}

		var code = value[..2];
		var numbers = NotNumberPattern().Replace(value, string.Empty);

		if (!IbanPattern().IsMatch(code + numbers)) {
			return null;
		}

		return new Iban(code, numbers);
	}

	[GeneratedRegex(@"^\w{2}\d{24}$")]
	private static partial Regex IbanPattern();

	[GeneratedRegex(@"\D")]
	private static partial Regex NotNumberPattern();
}