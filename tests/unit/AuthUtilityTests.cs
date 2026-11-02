using FaraBank.NETClient.Library.Modules.Authenticate;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace FaraBank.NETClient.Tests;

public sealed class AuthUtilityTests
{
	[Test]
	public void RefreshSkewIsSixtySeconds() {
		var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

		Assert.That(AuthUtility.AccessTokenRefreshSkew, Is.EqualTo(TimeSpan.FromSeconds(60)));
		Assert.That(AuthUtility.IsJwtExpired(now + 30, AuthUtility.AccessTokenRefreshSkew), Is.True);
		Assert.That(AuthUtility.IsJwtExpired(now + 3_600, AuthUtility.AccessTokenRefreshSkew), Is.False);
		Assert.That(AuthUtility.IsJwtExpired(now + 3_600, TimeSpan.Zero), Is.False);
		Assert.That(AuthUtility.IsJwtExpired(now - 120, TimeSpan.Zero), Is.True);
	}

	[Test]
	public void EncodesBase64UrlWithoutPadding() {
		var encoded = AuthUtility.Base64UrlEncode([0xFB, 0xEF, 0xFF]);

		Assert.That(encoded, Is.EqualTo("--__"));
		Assert.That(encoded, Does.Not.Contain("+"));
		Assert.That(encoded, Does.Not.Contain("/"));
		Assert.That(encoded, Does.Not.Contain("="));
	}

	[Test]
	public void PkceChallengeIsTheSha256OfTheVerifier() {
		var (verifier, challenge) = AuthUtility.GeneratePkceCodeChallenge();
		var hash = SHA256.HashData(Encoding.ASCII.GetBytes(verifier));

		Assert.That(challenge, Is.EqualTo(AuthUtility.Base64UrlEncode(hash)));
		Assert.That(verifier, Does.Match("^[A-Za-z0-9_-]{43}$"));
		Assert.That(challenge, Does.Match("^[A-Za-z0-9_-]{43}$"));
		Assert.That(AuthUtility.GeneratePkceCodeChallenge().Verifier, Is.Not.EqualTo(verifier));
	}

	[TestCase("https://auth.example/realms/fara", true)]
	[TestCase("http://localhost", true)]
	[TestCase("ftp://auth.example", false)]
	[TestCase("auth.example", false)]
	[TestCase("/realms/fara", false)]
	[TestCase("", false)]
	public void RecognizesAbsoluteHttpUrls(string value, bool expected) {
		Assert.That(AuthUtility.IsUrl(value), Is.EqualTo(expected));
	}

	[Test]
	public void RejectsARealmThatIsNotAnHttpUrl() {
		Assert.DoesNotThrow(() => AuthUtility.EnsureRealmUrl("https://auth.example/realms/fara"));

		var exception = Assert.Throws<InvalidOperationException>(() => AuthUtility.EnsureRealmUrl("not a url"));

		Assert.That(exception!.Message, Does.Contain("not a url"));
		Assert.That(exception.Message, Does.Contain("Auth__BaseUrl"));
	}

	[Test]
	public void KeepsPreviousTokensWhenTheRefreshOmitsThem() {
		var previous = Tokens("old-access", "old-refresh", "old-id");

		var kept = AuthUtility.ApplyRefresh(Tokens("new-access", "new-refresh", "new-id"), previous);
		var filled = AuthUtility.ApplyRefresh(Tokens("new-access", " ", ""), previous);

		Assert.That(kept!.AccessToken, Is.EqualTo("new-access"));
		Assert.That(kept.RefreshToken, Is.EqualTo("new-refresh"));
		Assert.That(kept.IdToken, Is.EqualTo("new-id"));
		Assert.That(filled!.RefreshToken, Is.EqualTo("old-refresh"));
		Assert.That(filled.IdToken, Is.EqualTo("old-id"));
		Assert.That(AuthUtility.ApplyRefresh(null, previous), Is.Null);
		Assert.That(AuthUtility.ApplyRefresh(Tokens("  ", "refresh", "id"), previous), Is.Null);
	}

	[Test]
	public async Task RefreshRequestReturnsNullWhenTheTokenEndpointRejectsTheCall() {
		var result = await RequestAsync(HttpStatusCode.Unauthorized, "nope");

		Assert.That(result.Tokens, Is.Null);
		Assert.That(result.Url, Is.EqualTo("https://auth.example/realms/fara/protocol/openid-connect/token"));
		Assert.That(result.Body, Is.EqualTo("grant_type=refresh_token&client_id=app&refresh_token=refresh"));
	}

	[TestCase("not-json")]
	[TestCase("""{"expires_in":60}""")]
	public async Task RefreshRequestReturnsNullWhenTheBodyIsNotTokens(string body) {
		var result = await RequestAsync(HttpStatusCode.OK, body);

		Assert.That(result.Tokens, Is.Null);
	}

	[Test]
	public async Task RefreshRequestReadsTokens() {
		const string json = """
			{
				"access_token": "access",
				"expires_in": 60,
				"refresh_expires_in": 120,
				"refresh_token": "next",
				"token_type": "Bearer",
				"id_token": "id",
				"not-before-policy": 0,
				"session_state": "session",
				"scope": "openid"
			}
			""";

		var result = await RequestAsync(HttpStatusCode.OK, json);

		Assert.That(result.Tokens, Is.Not.Null);
		Assert.That(result.Tokens!.AccessToken, Is.EqualTo("access"));
		Assert.That(result.Tokens.RefreshToken, Is.EqualTo("next"));
	}

	private static IssuedTokens Tokens(string access, string refresh, string id) => new(access, 1, 1, refresh, "Bearer", id, 0, "session", "openid");

	private static async Task<(IssuedTokens? Tokens, string? Url, string? Body)> RequestAsync(HttpStatusCode status, string body) {
		var handler = new RecordingHandler(status, body);
		using var http = new HttpClient(handler);
		var tokens = await AuthTokenRefresh.RequestAsync(http, "https://auth.example/realms/fara", "app", "refresh", CancellationToken.None);
		return (tokens, handler.Url, handler.Body);
	}

	private sealed class RecordingHandler(HttpStatusCode status, string body) : HttpMessageHandler
	{
		public string? Url { get; private set; }

		public string? Body { get; private set; }

		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) {
			Url = request.RequestUri?.AbsoluteUri;
			Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
			return new HttpResponseMessage(status) {
				Content = new StringContent(body),
			};
		}
	}
}
