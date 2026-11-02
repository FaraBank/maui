namespace FaraBank.NETClient.Library.Core;

public interface IAppNavigator
{
	Task GoToAsync(string route);
}