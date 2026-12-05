using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using MoveWindows.Core;

namespace MoveWindows.Hid;

public sealed class SimulatedMoveDevice : IMoveDevice, IAsyncDisposable
{
	private readonly object _gate = new object();

	private MoveButtons _buttons;

	private byte _trigger;

	private long _sequence;

	private bool _disposed;

	public MoveDeviceInfo Info { get; }

	public MoveControllerState? LatestState { get; private set; }

	public MoveOutputState Output { get; private set; }

	public event EventHandler<MoveControllerState>? StateChanged;

	public event EventHandler<Exception>? Faulted;

	public SimulatedMoveDevice(string stableId = "simulated-move-1", MoveModel model = MoveModel.Zcm1)
	{
		Info = new MoveDeviceInfo(stableId, stableId, model, 1356, (ushort)((model == MoveModel.Zcm2) ? 3166 : 981), MoveConnectionKind.Simulated, $"Simulated PS Move {model}", "simulated://input", "simulated://feature");
	}

	public void SetInput(MoveButtons buttons, byte trigger)
	{
		lock (_gate)
		{
			_buttons = buttons;
			_trigger = trigger;
		}
	}

	public async Task StartAsync(CancellationToken cancellationToken)
	{
		ObjectDisposedException.ThrowIf(_disposed, this);
		using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromMilliseconds(8.333333333333334));
		DateTimeOffset started = DateTimeOffset.UtcNow;
		try
		{
			while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
			{
				double totalSeconds = (DateTimeOffset.UtcNow - started).TotalSeconds;
				MoveButtons buttons;
				byte trigger;
				lock (_gate)
				{
					buttons = _buttons;
					trigger = _trigger;
				}
				DateTimeOffset utcNow = DateTimeOffset.UtcNow;
				Vector3 accelerometer = new Vector3((float)Math.Sin(totalSeconds) * 120f, 0f, 4096f);
				MoveControllerState e = (LatestState = new MoveControllerState(Motion: new MotionRawSample(accelerometer, new Vector3(0f, (float)Math.Sin(totalSeconds * 0.6) * 80f, 0f), (Info.Model == MoveModel.Zcm1) ? new Vector3?(Vector3.UnitX * 200f) : ((Vector3?)null), (ushort)_sequence, utcNow), StableId: Info.StableId, Sequence: Interlocked.Increment(ref _sequence), Timestamp: utcNow, Buttons: buttons, Trigger: trigger, Battery: new BatteryInfo(80, MoveBatteryStatus.Discharging, 4), Connection: MoveConnectionKind.Simulated, PollingRateHz: 120.0, EstimatedLatencyMs: 4.1, DroppedPackets: 0L));
				this.StateChanged?.Invoke(this, e);
			}
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
		}
		catch (Exception e2)
		{
			this.Faulted?.Invoke(this, e2);
			throw;
		}
	}

	public ValueTask SetOutputAsync(MoveOutputState output, CancellationToken cancellationToken = default(CancellationToken))
	{
		cancellationToken.ThrowIfCancellationRequested();
		Output = output;
		return ValueTask.CompletedTask;
	}

	public ValueTask<MovePairingInfo> ReadPairingInfoAsync(CancellationToken cancellationToken = default(CancellationToken))
	{
		return ValueTask.FromResult(new MovePairingInfo("aa:bb:cc:dd:ee:01", "11:22:33:44:55:66"));
	}

	public ValueTask SetHostAddressAsync(string hostAddress, CancellationToken cancellationToken = default(CancellationToken))
	{
		BluetoothAddress.Normalize(hostAddress);
		return ValueTask.CompletedTask;
	}

	public ValueTask DisposeAsync()
	{
		_disposed = true;
		return ValueTask.CompletedTask;
	}
}
