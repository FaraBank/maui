using FaraBank.NETClient.Library.Database;
using FaraBank.NETClient.Library.Modules.BankAccount;
using NodaTime;

namespace FaraBank.NETClient.Tests;

public sealed class BankAccountServiceTests
{
	private string path = string.Empty;

	private IBankAccountContract service = null!;

	[SetUp]
	public void SetUp() {
		DatabaseSchema.Reset();
		path = TestDatabase.CreatePath();
		var database = new TestDb(path);
		service = new BankAccountService(database);
		using var context = database.CreateDbContext();
		DatabaseSchema.MigrateAsync(context).GetAwaiter().GetResult();
	}

	[TearDown]
	public void TearDown() {
		DatabaseSchema.Reset();
		TestDatabase.Delete(path);
	}

	[Test]
	public void RejectsAnEmptyGlobalId() {
		var entity = Account();
		entity.GlobalID = Guid.Empty;

		AssertRejected(entity);
	}

	[TestCase("")]
	[TestCase(" ")]
	public void RejectsABlankIban(string iban) {
		var entity = Account();
		entity.Iban = iban;

		AssertRejected(entity);
	}

	[TestCase("")]
	[TestCase(" ")]
	public void RejectsABlankCurrency(string currency) {
		var entity = Account();
		entity.Currency = currency;

		AssertRejected(entity);
	}

	[Test]
	public async Task InsertsANewAccount() {
		var entity = Account();

		await service.SaveAsync(entity);

		var listed = await service.ListAsync();
		Assert.That(listed, Has.Count.EqualTo(1));
		Assert.That(listed[0].GlobalID, Is.EqualTo(entity.GlobalID));
		Assert.That(listed[0].Iban, Is.EqualTo(entity.Iban));
		Assert.That(listed[0].Id, Is.GreaterThan(0));
	}

	[Test]
	public async Task UpdatesTheSameGlobalIdAndKeepsIdAndCreated() {
		var id = Guid.NewGuid();
		await service.SaveAsync(Account(id, "old", 10));
		var inserted = await service.ListAsync();
		var replacement = Account(id, "new", 99);
		replacement.Created = Instant.FromUnixTimeMilliseconds(5_000);
		replacement.Currency = "EUR";
		replacement.BalanceSigned = 12.5m;

		await service.SaveAsync(replacement);

		var stored = await service.ListAsync();
		Assert.That(stored, Has.Count.EqualTo(1));
		Assert.That(stored[0].Id, Is.EqualTo(inserted[0].Id));
		Assert.That(stored[0].Created, Is.EqualTo(Instant.FromUnixTimeMilliseconds(10)));
		Assert.That(stored[0].Updated, Is.EqualTo(Instant.FromUnixTimeMilliseconds(99)));
		Assert.That(stored[0].HelperName, Is.EqualTo("new"));
		Assert.That(stored[0].Currency, Is.EqualTo("EUR"));
		Assert.That(stored[0].BalanceSigned, Is.EqualTo(12.5m));
	}

	[Test]
	public async Task ListsNewestUpdateFirst() {
		var older = Guid.NewGuid();
		var middle = Guid.NewGuid();
		var newer = Guid.NewGuid();
		await service.SaveAsync(Account(older, "old", 10));
		await service.SaveAsync(Account(middle, "mid", 20));
		await service.SaveAsync(Account(newer, "new", 30));

		var listed = await service.ListAsync();

		Assert.That(listed.Select(account => account.GlobalID), Is.EqualTo(new[] { newer, middle, older }));
	}

	private void AssertRejected(BankAccountEntity entity) {
		var exception = Assert.ThrowsAsync<InvalidOperationException>(async () => await service.SaveAsync(entity));
		Assert.That(exception!.Message, Is.EqualTo("Bank account GlobalID, IBAN, and currency are required."));
	}

	private static BankAccountEntity Account(Guid? id = null, string name = "A", long updated = 1) => new() {
		GlobalID = id ?? Guid.NewGuid(),
		Iban = "IR820540102680020817909002",
		Currency = "IRR",
		HelperName = name,
		Created = Instant.FromUnixTimeMilliseconds(10),
		Updated = Instant.FromUnixTimeMilliseconds(updated),
	};
}
