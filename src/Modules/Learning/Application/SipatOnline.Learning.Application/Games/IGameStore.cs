using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>The changes to the games of the library.</summary>
public interface IGameStore
{
    Task AddAsync(GameModule module, CancellationToken cancellationToken);

    /// <summary>False when there is no such game.</summary>
    Task<bool> UpdateAsync(GameModule module, CancellationToken cancellationToken);

    /// <summary>It leaves the trainings it is in. False when there is no such game.</summary>
    Task<bool> DeleteAsync(Guid moduleId, CancellationToken cancellationToken);

    /// <summary>Makes the given games count for the ranking, or stop counting; says how many changed.</summary>
    Task<int> SetCountsForRankingAsync(IReadOnlyCollection<Guid> moduleIds, bool counts, CancellationToken cancellationToken);
}
