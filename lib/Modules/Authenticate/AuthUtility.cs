using System.Security.Cryptography;
using System.Text;

namespace FaraBank.NETClient.Library.Modules.Authenticate;

internal static class AuthUtility
{
	internal static TimeSpan AccessTokenRefreshSkew { get; } = TimeSpan.FromSeconds(60);

	internal static bool IsJwtExpired(long expiration, TimeSpan skew) {
		var expiresAt = DateTimeOffset.FromUnixTimeSeconds(expiration);
		return expiresAt <= DateTimeOffset.UtcNow.Add(skew);
	}

	internal static (string Verifier, string Challenge) GeneratePkceCodeChallenge() {
		var bytes = RandomNumberGenerator.GetBytes(32);
		var verifier = Base64UrlEncode(bytes);
		var hash = SHA256.HashData(Encoding.ASCII.GetBytes(verifier));
		var challenge = Base64UrlEncode(hash);
		return (verifier, challenge);
	}

	internal static string Base64UrlEncode(byte[] bytes) {
		return Convert.ToBase64String(bytes)
			.TrimEnd('=')
			.Replace('+', '-')
			.Replace('/', '_');
	}

	internal static bool IsUrl(string value) {
		return Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
	}

	internal static void EnsureRealmUrl(string realmUrl) {
		if (!IsUrl(realmUrl)) {
			throw new InvalidOperationException($"value `{realmUrl}` is not valid url. Define it by env variable Auth__BaseUrl.");
		}
	}

	internal static IssuedTokens? ApplyRefresh(IssuedTokens? refreshed, IssuedTokens previous) {
		if (refreshed is null || string.IsNullOrWhiteSpace(refreshed.AccessToken)) {
			return null;
		}

		if (string.IsNullOrWhiteSpace(refreshed.RefreshToken)) {
			refreshed = refreshed with { RefreshToken = previous.RefreshToken };
		}

		if (string.IsNullOrWhiteSpace(refreshed.IdToken)) {
			refreshed = refreshed with { IdToken = previous.IdToken };
		}

		return refreshed;
	}
}