using FaraBank.Api.Version1Public;
using FaraBank.NETClient.Library.Configs;
using FaraBank.NETClient.Library.Database;
using FaraBank.NETClient.Library.Modules.Authenticate;
using FaraBank.NETClient.Library.Modules.BankEnterprise;
using Microsoft.EntityFrameworkCore;
using NodaTime;

namespace FaraBank.NETClient.Tests;

public sealed class BankEnterpriseSyncTests
{
	private string path = string.Empty;

	private TestDb factory = null!;

	private Client client = null!;

	private BankEnterpriseService service = null!;

	[SetUp]
	public void SetUp() {
		DatabaseSchema.Reset();
		path = TestDatabase.CreatePath();
		factory = new TestDb(path);
		client = new Client();
		service = new BankEnterpriseService(factory, client, new FakeAuth(), new ApiConfig("client"));
		using var context = factory.CreateDbContext();
		DatabaseSchema.MigrateAsync(context).GetAwaiter().GetResult();
	}

	[TearDown]
	public void TearDown() {
		DatabaseSchema.Reset();
		TestDatabase.Delete(path);
	}

	[Test]
	public async Task InsertsUpdatesAndClearsABlankLogo() {
		var id = Guid.NewGuid();
		await service.SyncAsync([Enterprise(id, "Old", "OLD", "logo.png")], CancellationToken.None);
		var created = (await StoredAsync()).Single().Created;

		await service.SyncAsync([Enterprise(id, "New", "NEW", "  ")], CancellationToken.None);

		var stored = await StoredAsync();
		Assert.That(client.EnterpriseReads, Is.Zero);
		Assert.That(stored, Has.Count.EqualTo(1));
		Assert.That(stored[0].GlobalID, Is.EqualTo(id));
		Assert.That(stored[0].Name, Is.EqualTo("New"));
		Assert.That(stored[0].Bic, Is.EqualTo("NEW"));
		Assert.That(stored[0].Logo, Is.Null);
		Assert.That(stored[0].OrderIndex, Is.EqualTo(0));
		Assert.That(stored[0].Created, Is.EqualTo(created));
	}

	[Test]
	public async Task SkipsAnEmptyGlobalId() {
		var id = Guid.NewGuid();

		await service.SyncAsync([
			new BankEnterprisePublicPortable { GlobalID = Guid.Empty, Name = "Nope", Bic = "NO" },
			Enterprise(id, "Yes", "YES", null),
		], CancellationToken.None);

		var stored = await StoredAsync();
		Assert.That(stored.Select(enterprise => enterprise.GlobalID), Is.EqualTo(new[] { id }));
	}

	[Test]
	public async Task ReplacesAMissingNameAndBicWithEmptyStrings() {
		var id = Guid.NewGuid();

		await service.SyncAsync([new BankEnterprisePublicPortable { GlobalID = id, Name = null!, Bic = null! }], CancellationToken.None);

		var stored = await StoredAsync();
		Assert.That(stored[0].Name, Is.Empty);
		Assert.That(stored[0].Bic, Is.Empty);
		Assert.That(stored[0].Logo, Is.Null);
	}

	[Test]
	public async Task DeletesEnterprisesMissingFromTheRemoteList() {
		var keep = Guid.NewGuid();
		var drop = Guid.NewGuid();
		await service.SyncAsync([
			Enterprise(keep, "Keep", "K", null),
			Enterprise(drop, "Drop", "D", "x"),
		], CancellationToken.None);

		await service.SyncAsync([Enterprise(keep, "Keep", "K", "logo.png")], CancellationToken.None);

		var stored = await StoredAsync();
		Assert.That(stored.Select(enterprise => enterprise.GlobalID), Is.EqualTo(new[] { keep }));
		Assert.That(stored[0].Logo, Is.EqualTo("logo.png"));
	}

	[Test]
	public async Task StoresOrderIndexAndKeepsCreated() {
		var id = Guid.NewGuid();
		var created = NodaTime.Instant.FromUnixTimeMilliseconds(50);
		await using (var context = factory.CreateDbContext()) {
			context.BankEnterprises.Add(new BankEnterpriseEntity {
				GlobalID = id,
				Name = "Old",
				Bic = "OLD",
				Logo = "keep",
				OrderIndex = 7,
				Created = created,
				Updated = created,
			});
			await context.SaveChangesAsync();
		}

		await service.SyncAsync([Enterprise(id, "Old", "OLD", "keep", 4)], CancellationToken.None);

		var stored = await StoredAsync();
		Assert.That(stored, Has.Count.EqualTo(1));
		Assert.That(stored[0].OrderIndex, Is.EqualTo(4));
		Assert.That(stored[0].Created, Is.EqualTo(created));
		Assert.That(stored[0].Logo, Is.EqualTo("keep"));
	}

	private async Task<List<BankEnterpriseEntity>> StoredAsync() {
		await using var context = factory.CreateDbContext();
		return await context.BankEnterprises.OrderBy(enterprise => enterprise.Name).ToListAsync();
	}

	private static BankEnterprisePublicPortable Enterprise(Guid id, string name, string bic, string? logo, int orderIndex = 0) => new() {
		GlobalID = id,
		Name = name,
		Bic = bic,
		Logo = logo,
		OrderIndex = orderIndex,
	};

	private sealed class FakeAuth : IAuthContract
	{
#pragma warning disable CS0067
		public event EventHandler? SessionChanged;
#pragma warning restore CS0067

		public Task<AuthStates> StateAsync(CancellationToken cancellationToken = default) => Task.FromResult<AuthStates>(AuthStates.UnauthenticatedInstance);

		public Task LogoutAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

		public Task LoginAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

		public Task<T> Call<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default) => action(cancellationToken);
	}
}
