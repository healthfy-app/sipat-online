using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>
/// A training on the calendar. Its days are the ones with a date, and <c>HeldOn</c> the ones it is held on, which a training
/// with no dated day has too; <c>LastDay</c> is the last it can be taken on, and
/// <c>CompanyOpenUntil</c>, on the last one a company has out, the day the company closes.
/// </summary>
public sealed record CalendarTrainingResponse(
    Guid Id,
    Guid CompanyId,
    string Title,
    bool IsOut,
    DateOnly FirstDay,
    DateOnly LastDay,
    IReadOnlyList<CalendarDayResponse> Days,
    IReadOnlyList<DateOnly> HeldOn,
    DateOnly? CompanyOpenUntil)
{
    public static CalendarTrainingResponse Of(CalendarTraining training) => new(
        training.Id,
        training.CompanyId,
        training.Title,
        training.IsOut,
        training.When.First,
        training.When.Last,
        [.. training.When.Days.Select(CalendarDayResponse.Of)],
        training.When.Held,
        training.CompanyOpenUntil);
}
