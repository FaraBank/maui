namespace FaraBank.NETClient.Application.Modules.LocalizedResource;

public class LocalizedResourceService : ILocalizedResourceContract
{
	string ILocalizedResourceContract.Localized(string key) {
		return key;
	}
}