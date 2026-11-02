using FaraBank.NETClient.Library.Database;
using NodaTime;

namespace FaraBank.NETClient.Tests;

public sealed class InstantConverterTests
{
	[Test]
	public void RoundTripsInstantThroughUnixMilliseconds() {
		var converter = new AppDbContext.InstantConverter();
		var toProvider = converter.ConvertToProviderExpression.Compile();
		var fromProvider = converter.ConvertFromProviderExpression.Compile();
		const long millis = 1_700_000_000_000;
		var instant = Instant.FromUnixTimeMilliseconds(millis);

		Assert.That(toProvider(instant), Is.EqualTo(millis));
		Assert.That(fromProvider(millis), Is.EqualTo(instant));
	}

	[Test]
	public void RoundTripsNullableInstantThroughUnixMilliseconds() {
		var converter = new AppDbContext.NullableInstantConverter();
		var toProvider = converter.ConvertToProviderExpression.Compile();
		var fromProvider = converter.ConvertFromProviderExpression.Compile();
		const long millis = 1_700_000_000_000;
		var instant = Instant.FromUnixTimeMilliseconds(millis);

		Assert.That(toProvider(null), Is.Null);
		Assert.That(fromProvider(null), Is.Null);
		Assert.That(toProvider(instant), Is.EqualTo(millis));
		Assert.That(fromProvider(millis), Is.EqualTo(instant));
	}
}
