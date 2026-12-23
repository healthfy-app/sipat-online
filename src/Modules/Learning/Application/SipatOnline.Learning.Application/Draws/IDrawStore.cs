using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>Where the draws are kept, each with its urn and what happened in its rounds.</summary>
public interface IDrawStore
{
    /// <summary>
    /// The draws of this training, held until the end of the caller's transaction: two people starting or setting ahead a
    /// draw in it take turns, and the second sees what the first did.
    /// </summary>
    Task HoldTrainingAsync(Guid sipatEventId, CancellationToken cancellationToken);

    Task<PrizeDraw?> FindAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken);

    /// <summary>The draws of one training of the company, newest first.</summary>
    Task<IReadOnlyList<PrizeDraw>> ListAsync(Guid tenantId, Guid sipatEventId, CancellationToken cancellationToken);

    /// <summary>Keeps a new draw with its urn and the photos of its prizes.</summary>
    Task AddAsync(PrizeDraw draw, IReadOnlyList<DrawPhoto> photos, CancellationToken cancellationToken);

    Task<DrawPhoto?> PhotoAsync(Guid tenantId, Guid drawId, int prize, CancellationToken cancellationToken);

    /// <summary>False when another pick took this place in the order at the same moment (two clicks, two screens): nothing is written.</summary>
    Task<bool> TryAddPickAsync(Guid tenantId, Guid drawId, DrawPick pick, CancellationToken cancellationToken);

    /// <summary>Ends a draw that still runs: published or cancelled. False when someone ended it first: nothing is written.</summary>
    Task<bool> TryEndAsync(Guid tenantId, Guid drawId, DrawStatus end, DateTimeOffset? publishedAt, CancellationToken cancellationToken);
}
