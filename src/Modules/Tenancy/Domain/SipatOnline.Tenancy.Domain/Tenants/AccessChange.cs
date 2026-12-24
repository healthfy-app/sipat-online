using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Tenants;

/// <summary>A change of a company's last open day, as its history keeps it: from which day to which, when, by whom and where it came from.</summary>
/// <param name="Reason">What the operation typed for it, when it did.</param>
/// <param name="IsReopening">The operation opened a closed company again: one of its renewals, counted with the ones bought on the site.</param>
public sealed record AccessChange(Guid CompanyId, DateOnly? Before, DateOnly? After, DateTimeOffset At, string Actor, AccessOrigin Origin,
    string? Reason = null, bool IsReopening = false)
{
    /// <summary>Where it came from in a few words, or what the operation typed; null when it typed nothing.</summary>
    public string? Note => AccessWords.From(Origin, Reason);

    /// <summary>The note and, after a dot, the mark of a reopening; empty when there is neither.</summary>
    public string From => $"{Note}{(IsReopening ? CompanyAccess.ReopeningMark : "")}".TrimStart(' ', '·');

    /// <summary>
    /// What the audit says: "old→new" as yyyy-MM-dd, "sem prazo" for no term, the note after a dot
    /// when there is one, and the mark of a reopening.
    /// </summary>
    public string Detail =>
        $"{AccessWords.Day(Before)}→{AccessWords.Day(After)}{(Note is { } note ? $" · {note}" : "")}{(IsReopening ? CompanyAccess.ReopeningMark : "")}";
}
