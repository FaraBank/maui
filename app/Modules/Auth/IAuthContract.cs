namespace FaraBank.NETClient.Modules.Auth;

public interface IAuthContract
{
	Task<AuthStates> StateAsync(CancellationToken cancellationToken = default);

	Task LogoutAsync(CancellationToken cancellationToken = default);

	Task LoginAsync(CancellationToken cancellationToken = default);
}