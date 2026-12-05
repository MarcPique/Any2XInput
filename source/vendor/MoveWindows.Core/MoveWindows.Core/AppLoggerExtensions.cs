using System;

namespace MoveWindows.Core;

public static class AppLoggerExtensions
{
	public static void Debug(this IAppLogger log, string source, string message)
	{
		log.Log(LogLevel.Debug, source, message);
	}

	public static void Info(this IAppLogger log, string source, string message)
	{
		log.Log(LogLevel.Info, source, message);
	}

	public static void Warning(this IAppLogger log, string source, string message, Exception? ex = null)
	{
		log.Log(LogLevel.Warning, source, message, ex);
	}

	public static void Error(this IAppLogger log, string source, string message, Exception? ex = null)
	{
		log.Log(LogLevel.Error, source, message, ex);
	}
}
