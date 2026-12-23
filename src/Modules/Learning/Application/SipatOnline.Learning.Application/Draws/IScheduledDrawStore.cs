using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>Where the draws set ahead wait for their hour, and how the platform draws one.</summary>
public interface IScheduledDrawStore
{
    /// <summary>
    /// A draw that still waits, held until the end of the caller's transaction: the platform drawing it, who changes it and
    /// who takes it out take turns. Null when it no longer waits.
    /// </summary>
    Task<PrizeDraw?> HoldAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken);

    /// <summary>Keeps a draw set ahead, new or changed while it waits, with the photos of its prizes (the ones it had before go).</summary>
    Task SaveScheduledAsync(PrizeDraw draw, IReadOnlyList<DrawPhoto> photos, CancellationToken cancellationToken);

    /// <summary>Takes out a draw set ahead that still waits, with its photos; false when it is no longer waiting.</summary>
    Task<bool> DeleteScheduledAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken);

    /// <summary>Every draw set ahead still waiting, of every company with the draw on, in a published training: only for the platform, which draws them at their hour.</summary>
    Task<IReadOnlyList<PrizeDraw>> ScheduledAsync(CancellationToken cancellationToken);

    /// <summary>A draw just held, as it came out: its urn with the fingerprint, its rounds, and published.</summary>
    Task PublishAsync(PrizeDraw drawn, CancellationToken cancellationToken);
}
