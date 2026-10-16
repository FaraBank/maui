namespace Microsoft.Maui.Controls;

public class Shell
{
	public static Shell Current { get; set; } = new();

	public Task GoToAsync(string state) => Task.CompletedTask;
}
