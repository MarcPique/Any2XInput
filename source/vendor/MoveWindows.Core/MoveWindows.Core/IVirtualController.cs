using System;
using System.Threading;
using System.Threading.Tasks;

namespace MoveWindows.Core;

public interface IVirtualController : IAsyncDisposable
{
	string Id { get; }

	event EventHandler<VirtualRumble>? RumbleReceived;

	ValueTask SubmitAsync(XboxControllerState state, CancellationToken cancellationToken = default(CancellationToken));
}
