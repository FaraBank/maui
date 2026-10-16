using Microsoft.EntityFrameworkCore;

namespace FaraBank.NETClient.Database;

internal static class DatabaseSchema
{
	private static readonly SemaphoreSlim Gate = new(1, 1);

	private static bool ready;

	public static async Task MigrateAsync(AppDbContext context, CancellationToken cancellationToken = default) {
		if (ready) {
			return;
		}

		await Gate.WaitAsync(cancellationToken);
		try {
			if (ready) {
				return;
			}

			await context.Database.MigrateAsync(cancellationToken);
			ready = true;
		} finally {
			Gate.Release();
		}
	}

	internal static void Reset() {
		Gate.Wait();
		try {
			ready = false;
		} finally {
			Gate.Release();
		}
	}
}