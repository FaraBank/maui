using FaraBank.Api.Version1Public;

namespace FaraBank.NETClient.Library.Modules.BankEnterprise;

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