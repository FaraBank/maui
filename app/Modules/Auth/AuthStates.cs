namespace FaraBank.NETClient.Modules.Auth;

public abstract record AuthStates
{
	public static Unauthenticated UnauthenticatedInstance { get; } = new();

	public sealed record Unauthenticated : AuthStates;

	public sealed record Authenticated(AuthTokens Tokens, UserDetails Details) : AuthStates;
}