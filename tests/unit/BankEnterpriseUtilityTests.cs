using FaraBank.NETClient.Library.Modules.BankEnterprise;

namespace FaraBank.NETClient.Tests;

public sealed class BankEnterpriseUtilityTests
{
	[Test]
	public void PortableCopiesIdentityAndLeavesLogoEmpty() {
		var id = Guid.NewGuid();
		var entity = new BankEnterpriseEntity {
			GlobalID = id,
			Name = "Mellat",
			Bic = "BKMTIRTH",
			Logo = "logo.png",
		};

		var portable = entity.Portable();

		Assert.That(portable.GlobalID, Is.EqualTo(id));
		Assert.That(portable.Name, Is.EqualTo("Mellat"));
		Assert.That(portable.Bic, Is.EqualTo("BKMTIRTH"));
		Assert.That(portable.Logo, Is.Null);
	}
}
