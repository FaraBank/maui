namespace FaraBank.NETClient.Library.Modules.BankAccount;

public interface IBankAccountContract
{
	Task SaveAsync(BankAccountEntity entity, CancellationToken cancellationToken = default);

	Task<IReadOnlyList<BankAccountEntity>> ListAsync(CancellationToken cancellationToken = default);
}