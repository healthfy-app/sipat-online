using SipatOnline.Sipats.Domain.Calendar;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>A training as it is kept, for the calendar: whose it is, where it stands, when it starts and ends, and its dated days.</summary>
public sealed record CalendarTrainingRow(
    Guid Id,
    Guid CompanyId,
    string Title,
    SipatEventStatus Status,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    IReadOnlyList<CalendarDay> Days);
