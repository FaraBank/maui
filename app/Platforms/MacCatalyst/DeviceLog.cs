using Foundation;
using Microsoft.Extensions.Logging;

namespace FaraBank.NETClient.Platforms.MacCatalyst;

internal static class DeviceLog
{
	public static void Write(LogLevel level, string category, string message) {
		var line = $"[{level}] {category}: {message}".Replace("%", "%%", StringComparison.Ordinal);
		NSLog(line);
	}
}