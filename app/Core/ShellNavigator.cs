using FaraBank.NETClient.Library.Core;

namespace FaraBank.NETClient.Application.Core;

public sealed class ShellNavigator : IAppNavigator
{
	public Task GoToAsync(string route) => Shell.Current.GoToAsync(route);
}