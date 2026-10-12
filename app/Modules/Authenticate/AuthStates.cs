using FaraBank.Api.Version1Public;

namespace FaraBank.NETClient.Modules.Authenticate;

public abstract record AuthStates
{
	public static Unauthenticated UnauthenticatedInstance { get; } = new();

	public sealed record Unauthenticated : AuthStates;

	public sealed record Authenticated(StoredTokens Tokens, LoggedInUser Details) : AuthStates;
}