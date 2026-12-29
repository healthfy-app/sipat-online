using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>What the operation's calendar reads, of every company at once.</summary>
public interface ISipatCalendarQueries
{
    /// <summary>
    /// The trainings that were not called off, of the companies that are on: the ones with a day in the months, and every
    /// one of a company still open when the months start, whose last one says until when. Each comes with its dated days,
    /// and the companies come with them.
    /// </summary>
    Task<SipatCalendarRows> ReadAsync(CalendarSpan span, CancellationToken cancellationToken);
}
