using Microsoft.Extensions.Logging;

namespace FaraBank.NETClient.Application.Core;

public sealed class DeviceLoggerProvider : ILoggerProvider
{
	public ILogger CreateLogger(string categoryName) => new DeviceLogger(categoryName);

	public void Dispose() => GC.SuppressFinalize(this);

	private sealed class DeviceLogger(string categoryName) : ILogger
	{
		public IDisposable? BeginScope<TState>(TState state)
			where TState : notnull => null;

		public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

		public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) {
			if (!IsEnabled(logLevel)) {
				return;
			}

			var message = formatter(state, exception);
			if (exception is not null) {
				message = string.IsNullOrEmpty(message) ? exception.ToString() : $"{message}{Environment.NewLine}{exception}";
			}

			DeviceLog.Write(logLevel, categoryName, message);
		}
	}
}