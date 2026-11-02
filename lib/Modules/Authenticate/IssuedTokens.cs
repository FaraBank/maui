using System.Text.Json.Serialization;

namespace FaraBank.NETClient.Library.Modules.Authenticate;

public record IssuedTokens(
	[property: JsonRequired]
	[property: JsonPropertyName("access_token")]
	string AccessToken,

	[property: JsonRequired]
	[property: JsonPropertyName("expires_in")]
	int ExpiresIn,

	[property: JsonRequired]
	[property: JsonPropertyName("refresh_expires_in")]
	int RefreshExpiresIn,

	[property: JsonRequired]
	[property: JsonPropertyName("refresh_token")]
	string RefreshToken,

	[property: JsonRequired]
	[property: JsonPropertyName("token_type")]
	string TokenType,

	[property: JsonRequired]
	[property: JsonPropertyName("id_token")]
	string IdToken,

	[property: JsonRequired]
	[property: JsonPropertyName("not-before-policy")]
	int NotBeforePolicy,

	[property: JsonRequired]
	[property: JsonPropertyName("session_state")]
	string SessionState,

	[property: JsonRequired]
	[property: JsonPropertyName("scope")]
	string Scope
);