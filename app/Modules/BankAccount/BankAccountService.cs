using FaraBank.NETClient.Database;
using Microsoft.EntityFrameworkCore;

namespace FaraBank.NETClient.Modules.BankAccount;

public class BankAccountService(IDbContextFactory<AppDbContext> contexts) : IBankAccountContract
{
	async Task IBankAccountContract.SaveAsync(BankAccountEntity entity, CancellationToken cancellationToken) {
		if (entity.GlobalID == Guid.Empty || string.IsNullOrWhiteSpace(entity.Iban) || string.IsNullOrWhiteSpace(entity.Currency)) {
			throw new InvalidOperationException("Bank account GlobalID, IBAN, and currency are required.");
		}

		await using var context = await contexts.CreateDbContextAsync(cancellationToken);
		await DatabaseSchema.MigrateAsync(context, cancellationToken);
		var existing = await context.BankAccounts.SingleOrDefaultAsync(account => account.GlobalID == entity.GlobalID, cancellationToken);
		if (existing is null) {
			context.BankAccounts.Add(entity);
		} else {
			entity.Id = existing.Id;
			entity.Created = existing.Created;
			context.Entry(existing).CurrentValues.SetValues(entity);
		}

		await context.SaveChangesAsync(cancellationToken);
	}

	async Task<IReadOnlyList<BankAccountEntity>> IBankAccountContract.ListAsync(CancellationToken cancellationToken) {
		await using var context = await contexts.CreateDbContextAsync(cancellationToken);
		await DatabaseSchema.MigrateAsync(context, cancellationToken);
		return await context.BankAccounts.OrderByDescending(account => account.Updated).ToListAsync(cancellationToken);
	}
}