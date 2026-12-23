using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>The games of the library: the operation's, and the ones each company made for itself.</summary>
public interface IGameReads
{
    /// <summary>Every game, by name, with how many places use each.</summary>
    Task<IReadOnlyList<LibraryGameModule>> ListAsync(CancellationToken cancellationToken);

    Task<GameModule?> FindAsync(Guid moduleId, CancellationToken cancellationToken);

    Task<bool> AllExistAsync(IReadOnlyCollection<Guid> moduleIds, CancellationToken cancellationToken);
}
