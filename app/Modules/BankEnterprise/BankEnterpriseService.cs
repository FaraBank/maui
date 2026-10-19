using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Configs;
using FaraBank.NETClient.Database;
using FaraBank.NETClient.Modules.Authenticate;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using System.Runtime.CompilerServices;

namespace FaraBank.NETClient.Modules.BankEnterprise;

public class BankEnterpriseService(IDbContextFactory<AppDbContext> contexts, Client api, IAuthContract authProvider, ApiConfig apiConfig) : IBankEnterpriseContract
{
	async Task<IEnumerable<BankEnterprisePublicPortable>> IBankEnterpriseContract.ListAsync(CancellationToken cancellationToken) {
		await using var context = await contexts.CreateDbContextAsync(cancellationToken);
		await DatabaseSchema.MigrateAsync(context, cancellationToken);
		return (await context.BankEnterprises.OrderBy(enterprise => enterprise.OrderIndex).ToListAsync(cancellationToken)).Select(BankEnterpriseUtility.Portable);
	}

	async IAsyncEnumerable<IEnumerable<BankEnterprisePublicPortable>> IBankEnterpriseContract.WatchAsync([EnumeratorCancellation] CancellationToken cancellationToken) {
		var bankEnterpriseProvider = (this as IBankEnterpriseContract)!;
		yield return await bankEnterpriseProvider.ListAsync(cancellationToken);
		var remote = await authProvider.Call(async (x) => await api.BankEnterprisesAsync(apiConfig.ClientID, x), cancellationToken);
		yield return (await SyncAsync(remote, cancellationToken)).Select(BankEnterpriseUtility.Portable);
	}

	internal async Task<IReadOnlyList<BankEnterpriseEntity>> SyncAsync(IEnumerable<BankEnterprisePublicPortable> enterprises, CancellationToken cancellationToken) {
		await using var context = await contexts.CreateDbContextAsync(cancellationToken);
		await DatabaseSchema.MigrateAsync(context, cancellationToken);
		var now = SystemClock.Instance.GetCurrentInstant();
		var incoming = enterprises.Where(enterprise => enterprise.GlobalID != Guid.Empty).ToList();
		var incomingIds = incoming.Select(enterprise => enterprise.GlobalID).ToHashSet();
		var existing = await context.BankEnterprises.ToListAsync(cancellationToken);
		var byGlobalId = existing.ToDictionary(enterprise => enterprise.GlobalID);

		foreach (var portable in incoming) {
			if (!byGlobalId.TryGetValue(portable.GlobalID, out var entity)) {
				entity = new BankEnterpriseEntity {
					GlobalID = portable.GlobalID,
					Created = now,
				};
				context.BankEnterprises.Add(entity);
				byGlobalId.Add(portable.GlobalID, entity);
			}

			entity.Name = portable.Name ?? string.Empty;
			entity.Bic = portable.Bic ?? string.Empty;
			entity.Logo = string.IsNullOrWhiteSpace(portable.Logo) ? null : portable.Logo;
			entity.Updated = now;
			entity.OrderIndex = portable.OrderIndex;
		}

		context.BankEnterprises.RemoveRange(existing.Where(enterprise => !incomingIds.Contains(enterprise.GlobalID)));
		await context.SaveChangesAsync(cancellationToken);
		return await context.BankEnterprises.OrderBy(enterprise => enterprise.OrderIndex).ToListAsync(cancellationToken);
	}
}