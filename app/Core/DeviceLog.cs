using Microsoft.Extensions.Logging;

namespace FaraBank.NETClient.Application.Core;

internal static class DeviceLog
{
	public static void Write(LogLevel level, string category, string message) {
#if ANDROID
		Platforms.Android.DeviceLog.Write(level, category, message);
#elif IOS
		Platforms.iOS.DeviceLog.Write(level, category, message);
#elif MACCATALYST
		Platforms.MacCatalyst.DeviceLog.Write(level, category, message);
#else
		System.Diagnostics.Debug.WriteLine($"[{level}] {category}: {message}");
#endif
	}
}