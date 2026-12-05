using System;

namespace MoveWindows.Core;

public interface IAppLogger
{
	void Log(LogLevel level, string source, string message, Exception? exception = null);
}
