using FaraBank.NETClient.Library.Modules.Authenticate;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FaraBank.NETClient.Library.Modules;

public record StoredTokens(
	[property: JsonRequired] IssuedTokens IssuedTokens,
	[property: JsonRequired] long AccessTokenExpiration,
	[property: JsonRequired] long RefreshTokenExpiration
)
{
	internal static StoredTokens From(IssuedTokens issuredToken) {
		var accessExpiration = GetJwtExpiry(issuredToken.AccessToken) ?? throw new InvalidDataException("Unable to extract access token's expiration.");
		var refreshExpiration = GetJwtExpiry(issuredToken.RefreshToken) ?? throw new InvalidDataException("Unable to extract refresh token's expiration.");
		return new(issuredToken, accessExpiration, refreshExpiration);
	}

	private static long? GetJwtExpiry(string jwt) {
		if (string.IsNullOrWhiteSpace(jwt)) {
			return null;
		}

		var parts = jwt.Split('.');
		if (parts.Length < 2) {
			return null;
		}

		try {
			var json = Encoding.UTF8.GetString(Base64UrlDecode(parts[1]));
			using var document = JsonDocument.Parse(json);
			if (!document.RootElement.TryGetProperty("exp", out var exp) || !exp.TryGetInt64(out var seconds)) {
				return null;
			}

			return seconds;
		} catch (FormatException) {
			return null;
		} catch (JsonException) {
			return null;
		} catch (ArgumentException) {
			return null;
		}
	}

	private static byte[] Base64UrlDecode(string value) {
		var padded = value.Replace('-', '+').Replace('_', '/');
		var remainder = padded.Length % 4;
		if (remainder > 0) {
			padded = padded.PadRight(padded.Length + (4 - remainder), '=');
		}

		return Convert.FromBase64String(padded);
	}
}