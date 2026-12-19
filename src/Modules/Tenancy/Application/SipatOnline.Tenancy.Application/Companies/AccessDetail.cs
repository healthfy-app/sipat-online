namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>What the record of a change of the last open day says: "old→new" as yyyy-MM-dd, "sem prazo" for no term.</summary>
internal static class AccessDetail
{
    public static string Of(DateOnly? old, DateOnly? changed) => $"{Day(old)}→{Day(changed)}";

    private static string Day(DateOnly? day) => day?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) ?? "sem prazo";
}
