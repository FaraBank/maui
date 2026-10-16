using FaraBank.Api.Version1Public;

namespace FaraBank.NETClient.Modules.BankEnterprise;

public static class BankEnterpriseUtility
{
	extension(BankEnterpriseEntity bankEnterprise)
	{
		public BankEnterprisePublicPortable Portable() => new() {
			GlobalID = bankEnterprise.GlobalID,
			Name = bankEnterprise.Name,
			Bic = bankEnterprise.Bic,
		};
	}
}