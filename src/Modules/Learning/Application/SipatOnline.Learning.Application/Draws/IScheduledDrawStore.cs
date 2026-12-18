namespace SipatOnline.Learning.Application.Draws;

/// <summary>Where the draws set ahead wait for their hour, and how the platform takes one to draw it.</summary>
public interface IScheduledDrawStore
{
    /// <summary>Keeps a draw set ahead, new or changed while it waits, with the photos of its prizes (the ones it had before go).</summary>
    Task SaveScheduledAsync(PrizeDraw draw, IReadOnlyList<DrawPhoto> photos, CancellationToken cancellationToken);

    /// <summary>Takes out a draw set ahead that still waits, with its photos; false when it is no longer waiting.</summary>
    Task<bool> DeleteScheduledAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken);

    /// <summary>Every draw set ahead still waiting, of every company with the draw on, in a published training: only for the platform, which draws them at their hour.</summary>
    Task<IReadOnlyList<PrizeDraw>> ScheduledAsync(CancellationToken cancellationToken);

    /// <summary>Takes a waiting draw to draw it: false when it is no longer waiting (another runner took it, or it was taken out).</summary>
    Task<bool> TryStartScheduledAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken);

    /// <summary>The urn of a draw set ahead, fixed when it is drawn, and its fingerprint.</summary>
    Task FixUrnAsync(Guid tenantId, Guid drawId, IReadOnlyList<DrawEntry> entries, string urnCode, CancellationToken cancellationToken);
}
