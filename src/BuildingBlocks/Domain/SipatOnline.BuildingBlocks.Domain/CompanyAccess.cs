using System.Globalization;

namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>
/// A company's time of use: the last day it is open, inclusive, counted in Brasília. A company with no date has no term and
/// nothing closes or freezes.
/// </summary>
/// <param name="Until">The last open day; null when the company has no term.</param>
public sealed record CompanyAccess(DateOnly? Until)
{
    /// <summary>How many days a purchase or a renewal opens a company for.</summary>
    public const int Days = 30;

    /// <summary>The code of the refusal of a closed company, at the login and at every door of the server.</summary>
    public const string ClosedCode = "sipat.company_closed";

    /// <summary>The audit action of every change of the last open day.</summary>
    public const string ChangedAction = "tenant.access_until";

    /// <summary>
    /// How the record of a change by the operation ends when it opened a closed company again: one of the company's
    /// renewals, counted with the renewals bought on the site.
    /// </summary>
    public const string ReopeningMark = " · reabertura";

    /// <summary>Whether a change from <paramref name="old"/> to <paramref name="changed"/> opens a company closed on <paramref name="today"/>.</summary>
    public static bool Reopens(DateOnly? old, DateOnly? changed, DateOnly today) =>
        old is { } before && before < today && changed is { } after && after >= today;

    /// <summary>A company with no term.</summary>
    public static CompanyAccess Open { get; } = new((DateOnly?)null);

    public bool HasTerm => Until is not null;

    /// <summary>Whether the term is over on the given day.</summary>
    public bool IsClosed(DateOnly today) => Until is { } until && today > until;

    /// <summary>Whether a training that ended at <paramref name="endsAt"/> is frozen at <paramref name="now"/>.</summary>
    public bool Freezes(DateTimeOffset endsAt, DateTimeOffset now) => HasTerm && now >= endsAt;

    /// <summary>
    /// Whether a training may end at <paramref name="endsAt"/>. A training ends at the midnight (UTC) after its last day, so the
    /// latest end allowed is the one after the company's last open day.
    /// </summary>
    public bool AllowsEnd(DateTimeOffset endsAt) =>
        Until is not { } until || endsAt <= new DateTimeOffset(until.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    /// <summary>What the people of a closed company read, at the login and on the closed screen.</summary>
    public static string ClosedMessage(DateOnly until, string company) =>
        $"A SIPAT da {company} terminou em {until.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}.";

    /// <summary>The last open day of a new purchase, from the day the company opens.</summary>
    public static DateOnly FirstUntil(DateOnly openedOn) => openedOn.AddDays(Days);

    /// <summary>The last open day after a renewal: from today, or from the current date when it is still ahead.</summary>
    public static DateOnly RenewedUntil(DateOnly? current, DateOnly today) =>
        (current is { } date && date > today ? date : today).AddDays(Days);
}
