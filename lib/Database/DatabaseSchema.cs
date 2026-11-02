using DbUp;
using Microsoft.EntityFrameworkCore;

namespace FaraBank.NETClient.Library.Database;

internal static class DatabaseSchema
{
	private const string ScriptPrefix = "FaraBank.NETClient.Library.Database.Scripts.";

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

			var connectionString = context.Database.GetConnectionString() ?? throw new InvalidOperationException("SQLite connection string is missing.");
			var upgrade = DeployChanges.To
				.SqliteDatabase(connectionString)
				.WithScriptsEmbeddedInAssembly(typeof(DatabaseSchema).Assembly, IsSchemaScript)
				.LogToNowhere()
				.Build();
			var result = upgrade.PerformUpgrade();
			if (!result.Successful) {
				throw result.Error ?? new InvalidOperationException("Database upgrade failed.");
			}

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

	private static bool IsSchemaScript(string name) => name.StartsWith(ScriptPrefix, StringComparison.Ordinal) && name.EndsWith(".sql", StringComparison.Ordinal);
}