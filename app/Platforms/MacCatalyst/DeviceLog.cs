using Foundation;
using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;

namespace FaraBank.NETClient.Application.Platforms.MacCatalyst;

internal static class DeviceLog
{
	public static void Write(LogLevel level, string category, string message) {
		// NSLog is variadic. A second P/Invoke argument is not passed on arm64,
		// so NSLog("%@", value) crashes in objc_msgSend. Pass one format string.
		var line = $"[{level}] {category}: {message}".Replace("%", "%%", StringComparison.Ordinal);
		using var format = new NSString(line);
		NativeNSLog(format.Handle);
	}

	[DllImport(ObjCRuntime.Constants.FoundationLibrary, EntryPoint = "NSLog")]
	private static extern void NativeNSLog(IntPtr format);
}