using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>
/// A SIPAT happens once a year, so each sale to a company that is still on expects another one a year later. A sale nine
/// months or more after an earlier one is that renewal, and takes the earlier one off the list; one before that is
/// something else the company bought, and both stay expected. What was due before the month we are in did not happen.
/// </summary>
internal static class RenewalForecast
{
    private const int MonthsApart = 9;

    /// <param name="byCompany">The sales of each company, the oldest first.</param>
    public static IReadOnlyList<ExpectedRenewal> Of(IReadOnlyList<FinanceCompany> companies, ILookup<Guid, LedgerEntry> byCompany, DateOnly today)
    {
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        return
        [
            .. companies.Where(company => company.IsActive)
                .SelectMany(company => Waiting(byCompany[company.Id]).Select(sale => Expected(company, sale)))
                .Where(renewal => renewal.Day >= thisMonth)
                .OrderBy(renewal => renewal.Day)
                .ThenBy(renewal => renewal.Company, StringComparer.OrdinalIgnoreCase),
        ];
    }

    /// <summary>The sales no later sale has renewed.</summary>
    private static List<LedgerEntry> Waiting(IEnumerable<LedgerEntry> sales)
    {
        var waiting = new List<LedgerEntry>();
        foreach (var sale in sales)
        {
            var renewed = waiting.FindIndex(earlier => earlier.Day.AddMonths(MonthsApart) <= sale.Day);
            if (renewed >= 0) waiting.RemoveAt(renewed);
            waiting.Add(sale);
        }

        return waiting;
    }

    /// <summary>The same value again, or what the site's table asks today for those people; above the table, the same value.</summary>
    private static ExpectedRenewal Expected(FinanceCompany company, LedgerEntry sale) => new(company.Id, company.Name, sale.Day.AddYears(1),
        sale.People, new RenewalAmount(sale.Value, PlanPrices.Of(company.Plan, sale.People)?.Value ?? sale.Value));
}
