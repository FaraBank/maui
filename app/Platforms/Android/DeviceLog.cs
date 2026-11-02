using Android.Util;
using Microsoft.Extensions.Logging;

namespace FaraBank.NETClient.Application.Platforms.Android;

internal static class DeviceLog
{
	public static void Write(LogLevel level, string category, string message) {
		var tag = category;
		var separator = category.LastIndexOf('.');
		if (separator >= 0 && separator < category.Length - 1) {
			tag = category[(separator + 1)..];
		}

		switch (level) {
			case LogLevel.Trace:
			case LogLevel.Debug:
				Log.Debug(tag, message);
				break;
			case LogLevel.Information:
				Log.Info(tag, message);
				break;
			case LogLevel.Warning:
				Log.Warn(tag, message);
				break;
			case LogLevel.Error:
				Log.Error(tag, message);
				break;
			case LogLevel.Critical:
				Log.Wtf(tag, message);
				break;
			default:
				break;
		}
	}
}