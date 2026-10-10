namespace FaraBank.NETClient.Modules.Auth;

public interface IAuthContract
{
	Task<AuthStates> StateAsync(CancellationToken cancellationToken = default);

	Task LogoutAsync(CancellationToken cancellationToken = default);

	Task LoginAsync(CancellationToken cancellationToken = default);

	Task<T> Call<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default);
}