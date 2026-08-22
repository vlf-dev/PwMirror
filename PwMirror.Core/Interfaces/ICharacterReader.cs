using PwMirror.Core.Models;

namespace PwMirror.Core.Interfaces;

public interface ICharacterReader
{
    ValueTask<CharacterIdentity?> ReadAsync(
        PwClient client,
        CancellationToken cancellationToken = default);
}
