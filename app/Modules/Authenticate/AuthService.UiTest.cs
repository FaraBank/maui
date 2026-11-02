using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Application.UiTesting;
using FaraBank.NETClient.Library.Modules;
using FaraBank.NETClient.Library.Modules.Authenticate;

namespace FaraBank.NETClient.Application.Modules.Authenticate;

public sealed class AuthService : IAuthContract
{
	private static readonly AuthStates SignedInState = new AuthStates.Authenticated(
		new StoredTokens(new IssuedTokens("access", 60, 120, "refresh", "Bearer", "id", 0, "session", "openid"), long.MaxValue / 2, long.MaxValue / 2),
		new LoggedInUser { Name = "UI Test" });

	private readonly bool signedIn = UiTestSession.SignedIn;

#pragma warning disable CS0067
	public event EventHandler? SessionChanged;
#pragma warning restore CS0067

	public Task<AuthStates> StateAsync(CancellationToken cancellationToken = default) {
		return Task.FromResult(signedIn ? SignedInState : AuthStates.UnauthenticatedInstance);
	}

	public Task LogoutAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

	public Task LoginAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

	public Task<T> Call<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default) {
		throw new InvalidOperationException("UI test session must not call the API.");
	}
}