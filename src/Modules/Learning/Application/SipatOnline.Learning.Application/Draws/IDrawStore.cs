namespace SipatOnline.Learning.Application.Draws;

/// <summary>Where the draws are kept, each with its urn and what happened in its rounds.</summary>
public interface IDrawStore
{
    Task<PrizeDraw?> FindAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken);

    /// <summary>The draws of the company (of one training, when given), newest first.</summary>
    Task<IReadOnlyList<PrizeDraw>> ListAsync(Guid tenantId, Guid? sipatEventId, CancellationToken cancellationToken);

    Task AddAsync(PrizeDraw draw, CancellationToken cancellationToken);

    /// <summary>False when another pick took this place in the order at the same moment (two clicks, two screens): nothing is written.</summary>
    Task<bool> TryAddPickAsync(Guid tenantId, Guid drawId, DrawPick pick, CancellationToken cancellationToken);

    Task SetStatusAsync(Guid tenantId, Guid drawId, DrawStatus status, DateTimeOffset? publishedAt, CancellationToken cancellationToken);
}
