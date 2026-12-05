using System;
using System.IO;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace MoveWindows.Core;

public sealed class FileAppLogger : IAppLogger, IAsyncDisposable
{
	private readonly string _path;

	private readonly Channel<string> _lines;

	private readonly CancellationTokenSource _stop = new CancellationTokenSource();

	private readonly Task _writer;

	private readonly long _maxBytes;

	public FileAppLogger(string path, long maxBytes = 5242880L)
	{
		_path = Path.GetFullPath(path);
		_maxBytes = maxBytes;
		Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
		_lines = Channel.CreateBounded<string>(new BoundedChannelOptions(4096)
		{
			FullMode = BoundedChannelFullMode.DropOldest,
			SingleReader = true,
			SingleWriter = false
		});
		_writer = Task.Run((Func<Task?>)WriteLoopAsync);
	}

	public void Log(LogLevel level, string source, string message, Exception? exception = null)
	{
		string value = message.Replace('\r', ' ').Replace('\n', ' ');
		string value2 = ((exception == null) ? string.Empty : (" | " + exception.GetType().Name + ": " + exception.Message.Replace('\r', ' ').Replace('\n', ' ')));
		_lines.Writer.TryWrite($"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [{level}] [{source}] {value}{value2}");
	}

	private async Task WriteLoopAsync()
	{
		_ = 2;
		try
		{
			await foreach (string item in _lines.Reader.ReadAllAsync(_stop.Token).ConfigureAwait(continueOnCapturedContext: false))
			{
				RotateIfNeeded();
				await File.AppendAllTextAsync(_path, item + Environment.NewLine, _stop.Token).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (OperationCanceledException) when (_stop.IsCancellationRequested)
		{
		}
	}

	private void RotateIfNeeded()
	{
		FileInfo fileInfo = new FileInfo(_path);
		if (!fileInfo.Exists || fileInfo.Length < _maxBytes)
		{
			return;
		}
		for (int num = 3; num >= 1; num--)
		{
			string text = ((num == 1) ? _path : $"{_path}.{num - 1}");
			string destFileName = $"{_path}.{num}";
			if (File.Exists(text))
			{
				File.Move(text, destFileName, overwrite: true);
			}
		}
	}

	public async ValueTask DisposeAsync()
	{
		_lines.Writer.TryComplete();
		try
		{
			await _writer.WaitAsync(TimeSpan.FromSeconds(2.0)).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (TimeoutException)
		{
			_stop.Cancel();
		}
		_stop.Dispose();
	}
}
