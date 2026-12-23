namespace SipatOnline.Learning.Application.Distribution;

/// <summary>The days a company already has: read to work out what changes in them, and changed in the transaction of who calls.</summary>
public interface IPublishedDays
{
    /// <summary>
    /// Nobody answers a game of the day, nor starts one of its videos, until the caller's transaction ends (who was doing it
    /// finishes first): what people did in the day, read after this, is all there is.
    /// </summary>
    Task HoldAsync(Guid trackId, CancellationToken cancellationToken);

    /// <summary>The day, beside the content it would be delivered with now; null when none of it was published.</summary>
    Task<PublishedDay?> FindAsync(Guid companyId, Guid trackId, LearningContentSnapshot now, CancellationToken cancellationToken);

    /// <summary>Someone watched or played something in the day.</summary>
    Task<bool> StartedAsync(Guid companyId, PublishedDay day, CancellationToken cancellationToken);

    /// <summary>What people did in the day, given the lessons about to leave it.</summary>
    Task<DayWork> WorkAsync(Guid companyId, PublishedDay day, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken);

    /// <summary>Writes the change, with the name and the content the day has from now on.</summary>
    Task ChangeAsync(Guid companyId, PublishedDay day, DayContent next, DayChange change, CancellationToken cancellationToken);
}
