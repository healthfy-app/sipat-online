namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>
/// The sales the report of a year needs, and no others: the ones of the year and of the one before it, to compare; the ones
/// still owed, of any year; and, of a company that bought since <see cref="Since"/>, everything it ever bought, because only
/// its older sales tell which of them the new ones renewed (<see cref="RenewalForecast"/>). Of one that has not bought since
/// then nothing more is expected, so its older sales would tell nothing.
/// </summary>
public sealed record SalesSpan(DateOnly From, DateOnly To, DateOnly Since)
{
    public static SalesSpan Of(int year, DateOnly today) =>
        new(new DateOnly(year - 1, 1, 1), new DateOnly(year, 12, 31), new DateOnly(today.Year, today.Month, 1).AddYears(-1));
}
