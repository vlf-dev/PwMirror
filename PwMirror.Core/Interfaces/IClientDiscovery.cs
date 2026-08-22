using PwMirror.Core.Models;

namespace PwMirror.Core.Interfaces;

public interface IClientDiscovery
{
    ValueTask<IReadOnlyList<PwClient>> RefreshAsync(CancellationToken cancellationToken = default);
}
