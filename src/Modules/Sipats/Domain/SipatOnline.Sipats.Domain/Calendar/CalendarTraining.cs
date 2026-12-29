namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>
/// A training as the calendar shows it: whose it is, its name, whether its participants already have it, and when it is.
/// </summary>
/// <param name="IsOut">Out for its participants; otherwise it is still being put together.</param>
/// <param name="CompanyOpenUntil">
/// The company's last open day, on the last training the company has out. Null on every other one, and when the company
/// has no term.
/// </param>
public sealed record CalendarTraining(Guid Id, Guid CompanyId, string Title, bool IsOut, TrainingStretch When, DateOnly? CompanyOpenUntil = null)
{
    /// <summary>The last day anything of it is on the calendar: its own, or the company's when that is further ahead.</summary>
    public DateOnly Until => CompanyOpenUntil > When.Last ? CompanyOpenUntil.Value : When.Last;

    /// <summary>Whether people can take it on a day: a draft is with nobody yet.</summary>
    public bool IsOpenOn(DateOnly day) => IsOut && When.First <= day && When.Last >= day;
}
