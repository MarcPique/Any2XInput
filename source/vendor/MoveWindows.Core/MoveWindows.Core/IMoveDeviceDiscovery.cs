using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MoveWindows.Core;

public interface IMoveDeviceDiscovery
{
	Task<IReadOnlyList<IMoveDevice>> FindAllAsync(CancellationToken cancellationToken = default(CancellationToken));
}
