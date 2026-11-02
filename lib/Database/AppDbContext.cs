using FaraBank.NETClient.Library.Modules.BankAccount;
using FaraBank.NETClient.Library.Modules.BankEnterprise;
using FaraBank.NETClient.Library.Modules.Currency;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using NodaTime;
using SQLitePCL;

namespace FaraBank.NETClient.Library.Database;

public class AppDbContext : DbContext
{
	static AppDbContext() => Batteries_V2.Init();

	public AppDbContext(DbContextOptions<AppDbContext> options)
		: base(options) {
	}

	public DbSet<BankAccountEntity> BankAccounts => this.Set<BankAccountEntity>();

	public DbSet<BankEnterpriseEntity> BankEnterprises => this.Set<BankEnterpriseEntity>();

	public DbSet<CurrencyEntity> Currencies => this.Set<CurrencyEntity>();

	protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) {
		configurationBuilder.Properties<Instant>().HaveConversion<InstantConverter>();
		configurationBuilder.Properties<Instant?>().HaveConversion<NullableInstantConverter>();
	}

	protected override void OnModelCreating(ModelBuilder modelBuilder) {
		modelBuilder.Entity<BankAccountEntity>().HasIndex(account => account.GlobalID).IsUnique();
		modelBuilder.Entity<BankEnterpriseEntity>().HasIndex(enterprise => enterprise.GlobalID).IsUnique();
		modelBuilder.Entity<CurrencyEntity>().HasIndex(currency => currency.GlobalID).IsUnique();
	}

	internal sealed class InstantConverter : ValueConverter<Instant, long>
	{
		public InstantConverter()
			: base(instant => instant.ToUnixTimeMilliseconds(), millis => Instant.FromUnixTimeMilliseconds(millis)) {
		}
	}

	internal sealed class NullableInstantConverter : ValueConverter<Instant?, long?>
	{
		public NullableInstantConverter()
			: base(
				instant => instant.HasValue ? instant.Value.ToUnixTimeMilliseconds() : null,
				millis => millis.HasValue ? Instant.FromUnixTimeMilliseconds(millis.Value) : null) {
		}
	}
}