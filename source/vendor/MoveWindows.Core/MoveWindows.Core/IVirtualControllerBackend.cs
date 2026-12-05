using System;
using System.Threading;
using System.Threading.Tasks;

namespace MoveWindows.Core;

public interface IVirtualControllerBackend : IAsyncDisposable
{
	string Name { get; }

	bool IsAvailable { get; }

	string Status { get; }

	Task RefreshStatusAsync(CancellationToken cancellationToken = default(CancellationToken));

	Task<IVirtualController> CreateXbox360Async(CancellationToken cancellationToken = default(CancellationToken));
}
