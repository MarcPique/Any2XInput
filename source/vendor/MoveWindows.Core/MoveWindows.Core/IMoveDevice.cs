using System;
using System.Threading;
using System.Threading.Tasks;

namespace MoveWindows.Core;

public interface IMoveDevice : IAsyncDisposable
{
	MoveDeviceInfo Info { get; }

	MoveControllerState? LatestState { get; }

	event EventHandler<MoveControllerState>? StateChanged;

	event EventHandler<Exception>? Faulted;

	Task StartAsync(CancellationToken cancellationToken);

	ValueTask SetOutputAsync(MoveOutputState output, CancellationToken cancellationToken = default(CancellationToken));

	ValueTask<MovePairingInfo> ReadPairingInfoAsync(CancellationToken cancellationToken = default(CancellationToken));

	ValueTask SetHostAddressAsync(string hostAddress, CancellationToken cancellationToken = default(CancellationToken));
}
