using FaraBank.NETClient.Library.Database;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FaraBank.NETClient.Tests;

internal static class TestDatabase
{
	public static string CreatePath() => Path.Combine(Path.GetTempPath(), $"fb-{Guid.NewGuid():N}.db");

	public static void Delete(string path) {
		SqliteConnection.ClearAllPools();
		foreach (var suffix in new[] { string.Empty, "-wal", "-shm" }) {
			var candidate = path + suffix;
			if (File.Exists(candidate)) {
				File.Delete(candidate);
			}
		}
	}
}

internal sealed class TestDb(string path) : IDbContextFactory<AppDbContext>
{
	private readonly DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path}").Options;

	public AppDbContext CreateDbContext() => new(options);

	public Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) => Task.FromResult(CreateDbContext());
}
