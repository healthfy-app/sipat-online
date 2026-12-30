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

    /// <summary>
    /// The same trainings, only the ones with a day of their own from <paramref name="first"/> to <paramref name="last"/>:
    /// what is asked of the days themselves, where the day a company closes changes nothing.
    /// </summary>
    Task<SipatCalendarRows> ReadBetweenAsync(DateOnly first, DateOnly last, CancellationToken cancellationToken);

    /// <summary>Every training of one company that was not called off; nothing when it has none, or when it is off.</summary>
    Task<SipatCalendarRows> ReadCompanyAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>
    /// The companies that are on and have some training that was not called off, by name. Without drafts, only the ones
    /// with some training out.
    /// </summary>
    Task<IReadOnlyList<CalendarCompanyRow>> ListCompaniesAsync(bool withDrafts, CancellationToken cancellationToken);
}
