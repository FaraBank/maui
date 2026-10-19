using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Configs;
using FaraBank.NETClient.Database;
using FaraBank.NETClient.Modules.Authenticate;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using System.Runtime.CompilerServices;

namespace FaraBank.NETClient.Modules.Currency;

public class CurrencyService(IDbContextFactory<AppDbContext> contexts, Client api, IAuthContract authProvider, ApiConfig apiConfig) : ICurrencyContract
{
	async Task<IEnumerable<CurrencyPublicPortable>> ICurrencyContract.ListAsync(CancellationToken cancellationToken) {
		await using var context = await contexts.CreateDbContextAsync(cancellationToken);
		await DatabaseSchema.MigrateAsync(context, cancellationToken);
		return (await context.Currencies.OrderBy(currency => currency.OrderIndex).ToListAsync(cancellationToken)).Select(CurrencyUtility.Portable);
	}

	async IAsyncEnumerable<IEnumerable<CurrencyPublicPortable>> ICurrencyContract.WatchAsync([EnumeratorCancellation] CancellationToken cancellationToken) {
		var currencyProvider = (this as ICurrencyContract)!;
		yield return await currencyProvider.ListAsync(cancellationToken);
		var remote = await authProvider.Call(async (x) => await api.CurrenciesAsync(apiConfig.ClientID, x), cancellationToken);
		yield return (await SyncAsync(remote, cancellationToken)).Select(CurrencyUtility.Portable);
	}

	internal async Task<IReadOnlyList<CurrencyEntity>> SyncAsync(IEnumerable<CurrencyPublicPortable> enterprises, CancellationToken cancellationToken) {
		await using var context = await contexts.CreateDbContextAsync(cancellationToken);
		await DatabaseSchema.MigrateAsync(context, cancellationToken);
		var now = SystemClock.Instance.GetCurrentInstant();
		var incoming = enterprises.Where(enterprise => enterprise.GlobalID != Guid.Empty).ToList();
		var incomingIds = incoming.Select(enterprise => enterprise.GlobalID).ToHashSet();
		var existing = await context.Currencies.ToListAsync(cancellationToken);
		var byGlobalId = existing.ToDictionary(enterprise => enterprise.GlobalID);

		foreach (var portable in incoming) {
			if (!byGlobalId.TryGetValue(portable.GlobalID, out var entity)) {
				entity = new CurrencyEntity {
					GlobalID = portable.GlobalID,
					Created = now,
				};
				context.Currencies.Add(entity);
				byGlobalId.Add(portable.GlobalID, entity);
			}

			entity.Name = portable.Name;
			entity.Key = portable.Key;
			entity.Symbol = portable.Symbol;
			entity.OrderIndex = portable.OrderIndex;
			entity.Updated = now;
		}

		context.Currencies.RemoveRange(existing.Where(x => !incomingIds.Contains(x.GlobalID)));
		await context.SaveChangesAsync(cancellationToken);
		return await context.Currencies.OrderBy(x => x.OrderIndex).ToListAsync(cancellationToken);
	}
}