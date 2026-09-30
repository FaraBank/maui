namespace FaraBank.NETClient.Modules.Auth;

public interface IAuthContract
{
	Task<AuthStates> StateAsync(CancellationToken cancellationToken = default);
}