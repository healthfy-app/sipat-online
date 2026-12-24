using System.Globalization;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>What the history of a company says of its last open day, of how many people it takes, and of where a change came from.</summary>
public static class AccessWords
{
    /// <summary>Where a change came from, or what the operation typed for one it made by hand; null when it typed nothing.</summary>
    public static string? From(AccessOrigin origin, string? typed) => origin switch
    {
        AccessOrigin.Purchase => "compra",
        AccessOrigin.Renewal => "renovação",
        AccessOrigin.RenewalUndone => "renovação desfeita",
        AccessOrigin.RenewalDaysTaken => "renovação desfeita (só os dias desta renovação)",
        _ => typed,
    };

    public static string Day(DateOnly? day) => day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "sem prazo";

    public static string People(int? people) => people?.ToString(CultureInfo.InvariantCulture) ?? "sem limite";
}
