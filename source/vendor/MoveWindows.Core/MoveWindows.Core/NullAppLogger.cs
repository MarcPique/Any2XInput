using System;

namespace MoveWindows.Core;

public sealed class NullAppLogger : IAppLogger
{
	public static NullAppLogger Instance { get; } = new NullAppLogger();

	public void Log(LogLevel level, string source, string message, Exception? exception = null)
	{
	}
}
