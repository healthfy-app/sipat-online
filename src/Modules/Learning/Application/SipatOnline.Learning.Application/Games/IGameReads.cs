using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>The games of the library: the operation's, and the ones each company made for itself.</summary>
public interface IGameReads
{
    /// <summary>Every game, by name, with how many places use each.</summary>
    Task<IReadOnlyList<LibraryGameModule>> ListAsync(CancellationToken cancellationToken);

    /// <summary>The operation's games and the ones of this company, by name, with how many places of its trainings use each.</summary>
    Task<IReadOnlyList<LibraryGameModule>> ListForAsync(Guid companyId, CancellationToken cancellationToken);

    Task<GameModule?> FindAsync(Guid moduleId, CancellationToken cancellationToken);

    /// <summary>Those of these games that exist, in any order.</summary>
    Task<IReadOnlyList<GameModule>> FindManyAsync(IReadOnlyCollection<Guid> moduleIds, CancellationToken cancellationToken);

    Task<bool> AllExistAsync(IReadOnlyCollection<Guid> moduleIds, CancellationToken cancellationToken);

    /// <summary>
    /// Those of these games that the training of this company cannot have, with their names: the ones another company made
    /// for itself. A model of the operation belongs to no company and reaches them all: for it, the ones of any company.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, string>> ForeignAsync(IReadOnlyCollection<Guid> moduleIds, Guid? companyId, CancellationToken cancellationToken);

    /// <summary>The trainings that have the game, between their videos or in the middle of one.</summary>
    Task<Page<UsingTraining>> TrainingsAsync(Guid moduleId, ListAsked list, CancellationToken cancellationToken);
}
