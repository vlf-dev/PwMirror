using PwMirror.Core.Models;

namespace PwMirror.Core.Interfaces;

public interface IProcessCatalog
{
    ValueTask<IReadOnlyList<ProcessSnapshot>> FindByNamesAsync(
        IReadOnlyCollection<string> processNames,
        CancellationToken cancellationToken = default);
}
