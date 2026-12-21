namespace SipatOnline.Learning.Application.Draws;

/// <summary>Where the draws are kept, each with its urn and what happened in its rounds.</summary>
public interface IDrawStore
{
    Task<PrizeDraw?> FindAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken);

    /// <summary>The draws of the company (of one training, when given), newest first.</summary>
    Task<IReadOnlyList<PrizeDraw>> ListAsync(Guid tenantId, Guid? sipatEventId, CancellationToken cancellationToken);

    /// <summary>The draws of the company for the lists, newest first, without reading their whole urns (see <see cref="DrawOutline"/>).</summary>
    Task<IReadOnlyList<DrawOutline>> OutlinesAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>The entries of one person in the urns of the company, by draw.</summary>
    Task<IReadOnlyDictionary<Guid, DrawEntry>> EntriesOfAsync(Guid tenantId, Guid personId, CancellationToken cancellationToken);

    /// <summary>Keeps a new draw with its urn and the photos of its prizes.</summary>
    Task AddAsync(PrizeDraw draw, IReadOnlyList<DrawPhoto> photos, CancellationToken cancellationToken);

    Task<DrawPhoto?> PhotoAsync(Guid tenantId, Guid drawId, int prize, CancellationToken cancellationToken);

    /// <summary>False when another pick took this place in the order at the same moment (two clicks, two screens): nothing is written.</summary>
    Task<bool> TryAddPickAsync(Guid tenantId, Guid drawId, DrawPick pick, CancellationToken cancellationToken);

    Task SetStatusAsync(Guid tenantId, Guid drawId, DrawStatus status, DateTimeOffset? publishedAt, CancellationToken cancellationToken);

}
