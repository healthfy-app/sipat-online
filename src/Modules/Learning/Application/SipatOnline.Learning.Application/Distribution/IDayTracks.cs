using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>The days (tracks) of a company's training, read and changed in the transaction of who calls.</summary>
public interface IDayTracks
{
    /// <summary>
    /// Nobody answers a game of the days the training already has, nor starts one of their videos, until the caller's
    /// transaction ends (who was doing it finishes first): what people did in them, read after this, is all there is.
    /// The company is held before the days. A day created now needs it, and asking for it with the days already held would
    /// make everyone in them wait for the people being brought in or promoted.
    /// </summary>
    Task HoldAsync(Guid tenantId, Guid sipatId, CancellationToken token);

    /// <summary>The day of the training made from the course given, if it was delivered before.</summary>
    Task<Guid?> FindAsync(Guid tenantId, Guid sipatId, Guid courseId, CancellationToken token);

    /// <summary>Gives the day its title, place and date in the training.</summary>
    Task PlaceAsync(Guid tenantId, Guid trackId, ProgramDay day, int position, CancellationToken token);

    /// <summary>
    /// When each day of the training opens: on its own date, where the training says so (a day without one is open); all
    /// of them at once where it does not. A day taken out of the training, still with who had it, follows the same.
    /// </summary>
    Task SetOpeningAsync(Guid tenantId, Guid sipatId, CancellationToken token);

    /// <summary>Writes what was changed so far, inside the transaction.</summary>
    Task SaveAsync(CancellationToken token);
}
