using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;
using MoveWindows.Core;

namespace MoveWindows.Hid;

public sealed class WindowsHidMoveDevice : IMoveDevice, IAsyncDisposable
{
	private readonly IAppLogger _log;

	private readonly SemaphoreSlim _outputLock = new SemaphoreSlim(1, 1);

	private SafeFileHandle? _inputHandle;

	private FileStream? _stream;

	private int _outputReportLength = 9;

	private long _sequence;

	private long _dropped;

	private byte? _lastPacketSequence;

	private long _lastTick;

	private double _pollingRate;

	private bool _disposed;

	public MoveDeviceInfo Info { get; }

	public MoveControllerState? LatestState { get; private set; }

	public event EventHandler<MoveControllerState>? StateChanged;

	public event EventHandler<Exception>? Faulted;

	public WindowsHidMoveDevice(MoveDeviceInfo info, IAppLogger? log = null)
	{
		Info = info;
		_log = log ?? NullAppLogger.Instance;
	}

	public async Task StartAsync(CancellationToken cancellationToken)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		_inputHandle = NativeMethods.OpenHid(Info.InputPath, overlapped: true);
		if (_inputHandle.IsInvalid)
		{
			throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to open " + Info.DisplayName + " input collection.");
		}
		WindowsHidMoveDevice windowsHidMoveDevice = this;
		ushort? num = GetCapabilities(_inputHandle)?.OutputReportByteLength;
		int outputReportLength;
		if (num.HasValue)
		{
			ushort valueOrDefault = num.GetValueOrDefault();
			if (valueOrDefault > 0)
			{
				outputReportLength = valueOrDefault;
				goto IL_00b9;
			}
		}
		outputReportLength = 9;
		goto IL_00b9;
		IL_00b9:
		windowsHidMoveDevice._outputReportLength = outputReportLength;
		_stream = new FileStream(_inputHandle, FileAccess.ReadWrite, Math.Max(64, _outputReportLength), isAsync: true);
		byte[] readBuffer = new byte[Math.Max(64, (int)(GetCapabilities(_inputHandle)?.InputReportByteLength ?? 64))];
		_lastTick = Stopwatch.GetTimestamp();
		_log.Info("WindowsHidMoveDevice", $"Input started: {Info.StableId}, {Info.Connection}, {Info.InputPath}");
		try
		{
			while (!cancellationToken.IsCancellationRequested)
			{
				int num2 = await _stream.ReadAsync(readBuffer, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				if (num2 == 0)
				{
					throw new IOException("The PS Move HID endpoint closed.");
				}
				if (!PsMoveReportParser.TryParse(readBuffer.AsSpan(0, num2), Info.Model, out var decoded))
				{
					continue;
				}
				long timestamp = Stopwatch.GetTimestamp();
				double num3 = (double)(timestamp - _lastTick) / (double)Stopwatch.Frequency;
				_lastTick = timestamp;
				if (num3 > 0.0)
				{
					double num4 = 1.0 / num3;
					_pollingRate = ((_pollingRate <= 0.0) ? num4 : (_pollingRate * 0.9 + num4 * 0.1));
				}
				byte? lastPacketSequence = _lastPacketSequence;
				if (lastPacketSequence.HasValue)
				{
					byte valueOrDefault2 = lastPacketSequence.GetValueOrDefault();
					byte b = (byte)((valueOrDefault2 + 1) & 0xF);
					int num5 = (decoded.PacketSequence - b + 16) & 0xF;
					switch (num5)
					{
					case 1:
					case 2:
					case 3:
					case 4:
					case 5:
					case 6:
					case 7:
						_dropped += num5;
						break;
					}
				}
				_lastPacketSequence = decoded.PacketSequence;
				DateTimeOffset utcNow = DateTimeOffset.UtcNow;
				MoveControllerState e = (LatestState = new MoveControllerState(Info.StableId, Interlocked.Increment(ref _sequence), utcNow, decoded.Buttons, decoded.Trigger, decoded.Battery, new MotionRawSample(decoded.Accelerometer, decoded.Gyroscope, decoded.Magnetometer, decoded.DeviceTimestamp, utcNow), Info.Connection, _pollingRate, num3 * 500.0, Interlocked.Read(in _dropped)));
				this.StateChanged?.Invoke(this, e);
			}
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
		}
		catch (Exception ex2)
		{
			_log.Warning("WindowsHidMoveDevice", "Input stopped with a device error: " + Info.StableId, ex2);
			this.Faulted?.Invoke(this, ex2);
			throw;
		}
	}

	public async ValueTask SetOutputAsync(MoveOutputState output, CancellationToken cancellationToken = default(CancellationToken))
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		await _outputLock.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			bool flag = _inputHandle == null || _inputHandle.IsInvalid || _inputHandle.IsClosed;
			using SafeFileHandle? temporary = (flag ? NativeMethods.OpenHid(Info.InputPath, overlapped: false) : null);
			SafeFileHandle? obj = (flag ? temporary : _inputHandle);
			if (obj == null || obj.IsInvalid)
			{
				throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to open PS Move output collection.");
			}
			byte[] array = new byte[Math.Max(9, _outputReportLength)];
			array[0] = 6;
			array[2] = output.Led.R;
			array[3] = output.Led.G;
			array[4] = output.Led.B;
			array[6] = output.Rumble;
			if (!NativeMethods.HidD_SetOutputReport(obj, array, array.Length))
			{
				if (_stream == null)
				{
					throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to send PS Move output report.");
				}
				await _stream.WriteAsync(array, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
				await _stream.FlushAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		finally
		{
			_outputLock.Release();
		}
	}

	public ValueTask<MovePairingInfo> ReadPairingInfoAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		cancellationToken.ThrowIfCancellationRequested();
		return ValueTask.FromResult(ReadPairingInfo(Info.FeaturePath ?? Info.InputPath, Info.Model, Info.Connection));
	}

	public ValueTask SetHostAddressAsync(string hostAddress, CancellationToken cancellationToken = default(CancellationToken))
	{
		cancellationToken.ThrowIfCancellationRequested();
		string path = Info.FeaturePath ?? Info.InputPath;
		using SafeFileHandle safeFileHandle = NativeMethods.OpenHid(path, overlapped: false);
		if (safeFileHandle.IsInvalid)
		{
			throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to open the PS Move pairing collection.");
		}
		byte[] array = new byte[23];
		array[0] = 5;
		BluetoothAddress.ToReportBytes(hostAddress).CopyTo(array, 1);
		if (!NativeMethods.HidD_SetFeature(safeFileHandle, array, array.Length))
		{
			throw new Win32Exception(Marshal.GetLastWin32Error(), "The PS Move rejected the Bluetooth host address feature report.");
		}
		if (!ReadPairingInfo(path, Info.Model, Info.Connection).IsPairedTo(hostAddress))
		{
			throw new IOException("The PS Move host address did not match after write verification.");
		}
		return ValueTask.CompletedTask;
	}

	internal static MovePairingInfo ReadPairingInfo(string path, MoveModel model, MoveConnectionKind connection)
	{
		using SafeFileHandle safeFileHandle = NativeMethods.OpenHid(path, overlapped: false);
		if (safeFileHandle.IsInvalid)
		{
			throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to open the PS Move feature collection.");
		}
		int[] array = ((model != MoveModel.Zcm2 || connection != MoveConnectionKind.Bluetooth) ? new int[2] { 16, 20 } : new int[2] { 20, 16 });
		for (int i = 0; i < array.Length; i++)
		{
			byte[] array2 = new byte[array[i]];
			array2[0] = 4;
			if (NativeMethods.HidD_GetFeature(safeFileHandle, array2, array2.Length) && array2.AsSpan(1, 6).IndexOfAnyExcept<byte>(0) >= 0)
			{
				return new MovePairingInfo(BluetoothAddress.FromReportBytes(array2.AsSpan(1, 6)), BluetoothAddress.FromReportBytes(array2.AsSpan(10, 6)));
			}
		}
		throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to read PS Move Bluetooth address feature report 0x04.");
	}

	private static NativeMethods.HidpCaps? GetCapabilities(SafeFileHandle handle)
	{
		if (!NativeMethods.HidD_GetPreparsedData(handle, out var preparsedData))
		{
			return null;
		}
		try
		{
			NativeMethods.HidpCaps capabilities;
			return (NativeMethods.HidP_GetCaps(preparsedData, out capabilities) >= 0) ? new NativeMethods.HidpCaps?(capabilities) : ((NativeMethods.HidpCaps?)null);
		}
		finally
		{
			NativeMethods.HidD_FreePreparsedData(preparsedData);
		}
	}

	public async ValueTask DisposeAsync()
	{
		if (!_disposed)
		{
			_disposed = true;
			try
			{
				await SetOutputSafeOffAsync().ConfigureAwait(continueOnCapturedContext: false);
			}
			catch
			{
			}
			_stream?.Dispose();
			_inputHandle?.Dispose();
			_outputLock.Dispose();
		}
	}

	private async ValueTask SetOutputSafeOffAsync()
	{
		if (_inputHandle != null && !_inputHandle.IsInvalid && !_inputHandle.IsClosed)
		{
			byte[] array = new byte[Math.Max(9, _outputReportLength)];
			array[0] = 6;
			if (_stream != null)
			{
				using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
				await _stream.WriteAsync(array, timeout.Token).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
	}
}
