using System.Globalization;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>A change of a company's last open day, as its history keeps it: from which day to which, when, by whom and where it came from.</summary>
/// <param name="Reason">What the operation typed for it, when it did.</param>
/// <param name="IsReopening">The operation opened a closed company again: one of its renewals, counted with the ones bought on the site.</param>
public sealed record AccessChange(Guid CompanyId, DateOnly? Before, DateOnly? After, DateTimeOffset At, string Actor, AccessOrigin Origin,
    string? Reason = null, bool IsReopening = false)
{
    /// <summary>Where it came from in a few words, or what the operation typed; null when it typed nothing.</summary>
    public string? Note => Origin switch
    {
        AccessOrigin.Purchase => "compra",
        AccessOrigin.Renewal => "renovação",
        AccessOrigin.RenewalUndone => "renovação desfeita",
        AccessOrigin.RenewalDaysTaken => "renovação desfeita (só os dias desta renovação)",
        _ => Reason,
    };

    /// <summary>
    /// What the page of the company and its audit say: "old→new" as yyyy-MM-dd, "sem prazo" for no term, the note after a dot
    /// when there is one, and the mark of a reopening.
    /// </summary>
    public string Detail => $"{Day(Before)}→{Day(After)}{(Note is { } note ? $" · {note}" : "")}{(IsReopening ? CompanyAccess.ReopeningMark : "")}";

    private static string Day(DateOnly? day) => day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "sem prazo";
}
