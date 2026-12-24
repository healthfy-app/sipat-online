using System.Globalization;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>What the history says of the companies of the market.</summary>
public static class MarketWords
{
    public static string EmployeesChanged(string company, int? before, int? after) => $"{company} · {People(before)}→{People(after)}";

    /// <summary>What a list brought.</summary>
    public static string Registered(MarketCompaniesAdded brought) =>
        $"incluídas: {brought.Added}, já estavam: {brought.Repeated}, completadas: {brought.Completed}";

    private static string People(int? employees) => employees?.ToString(CultureInfo.InvariantCulture) ?? "sem número";
}
