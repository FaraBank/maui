namespace FaraBank.NETClient.Application.UiTesting;

internal static class UiTestSession
{
	public static bool IsActive => Mode is "signed-in" or "signed-out";

	public static bool SignedIn => Mode == "signed-in";

	private static string? Mode { get; set; }

	public static void Apply(string? mode) => Mode = mode;
}