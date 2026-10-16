using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FaraBank.NETClient.Database;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
	public AppDbContext CreateDbContext(string[] args) {
		var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite("Data Source=fb.db").Options;
		return new AppDbContext(options);
	}
}
