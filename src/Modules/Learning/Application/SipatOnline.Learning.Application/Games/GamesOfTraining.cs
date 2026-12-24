using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Games;

/// <summary>
/// The games a training can have: the operation's and, in a company's, the ones it made for itself. A model of the
/// operation is taken by every company, so it has none of theirs.
/// </summary>
public sealed class GamesOfTraining(IGameReads library)
{
    /// <summary>Why one of these games cannot be in this training; null when all of them can.</summary>
    public async Task<DomainError?> RefuseAsync(IReadOnlyCollection<Guid> gameIds, PlatformCourse training, CancellationToken cancellationToken)
    {
        if (!await library.AllExistAsync(gameIds, cancellationToken)) return GameErrors.ModuleNotFound;
        var foreign = await library.ForeignAsync(gameIds, training.TenantId, cancellationToken);
        return foreign.Count == 0 ? null : GameErrors.OfACompany(foreign.Values.First());
    }
}
