using System.Text.Json.Serialization;

namespace FaraBank.NETClient.Modules.Auth;

public record IssuedTokens(
	[property: JsonPropertyName("access_token")]
	string AccessToken,

	[property: JsonPropertyName("expires_in")]
	int ExpiresIn,

	[property: JsonPropertyName("refresh_expires_in")]
	int RefreshExpiresIn,

	[property: JsonPropertyName("refresh_token")]
	string RefreshToken,

	[property: JsonPropertyName("token_type")]
	string TokenType,

	[property: JsonPropertyName("id_token")]
	string IdToken,

	[property: JsonPropertyName("not_before_policy")]
	int NotBeforePolicy,

	[property: JsonPropertyName("session_state")]
	string SessionState,

	[property: JsonPropertyName("scope")]
	string Scope
);