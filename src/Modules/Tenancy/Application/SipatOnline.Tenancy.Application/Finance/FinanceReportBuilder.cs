using SipatOnline.Tenancy.Domain.Finance;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>
/// Turns the sales into the year the screen shows. A sale belongs to the month of its day; what has not come in counts as
/// to receive in the month it is due, and what is late moves, in the months ahead, to the month we are in.
/// </summary>
internal static class FinanceReportBuilder
{
    private const int MonthsInYear = 12;

    /// <summary>The month we are in and the twelve after it: a sale of this month renews in the last one.</summary>
    private const int MonthsAhead = MonthsInYear + 1;

    /// <summary>The year asked for; none, or one out of reach, is the year we are in.</summary>
    public static int YearOf(int? asked, DateOnly today) =>
        asked is { } year && year >= DirectSaleRules.FirstDay.Year && year <= today.Year + DirectSaleRules.YearsAhead ? year : today.Year;

    /// <param name="entries">The sales <see cref="SalesSpan"/> asks for, the oldest first.</param>
    /// <param name="sold">Every year that has a sale.</param>
    public static FinanceReport Build(IReadOnlyList<FinanceCompany> companies, IReadOnlyList<LedgerEntry> entries, IReadOnlyList<int> sold, DateOnly today, int year)
    {
        var known = companies.Select(company => company.Id).ToHashSet();
        var renewals = RenewalForecast.Of(companies, entries.ToLookup(entry => entry.CompanyId ?? Guid.Empty), today);
        var inYear = entries.Where(entry => entry.Day.Year == year).ToList();
        var rows = Rows(companies, known, [.. entries.Where(entry => entry.Day.Year == year || !entry.Received)], year);
        var late = entries.Where(entry => !entry.Received && entry.Day < today).ToList();
        var totals = new FinanceTotals(
            Received: rows.Sum(row => row.Received),
            ToReceive: rows.Sum(row => row.ToReceive),
            Overdue: late.Sum(entry => entry.Value),
            OverdueSales: late.Count,
            Sales: inYear.Count,
            SiteSales: inYear.Count(entry => entry.Origin == FinanceSaleOrigin.Site),
            Companies: rows.Count(row => row.Sales.Count > 0),
            People: rows.Sum(row => row.People),
            PreviousReceived: entries.Where(entry => entry.Received && entry.Day.Year == year - 1).Sum(entry => entry.Value),
            Renewal: Sum(renewals.Where(renewal => renewal.Day.Year == year)));
        var months = Enumerable.Range(1, MonthsInYear)
            .Select(month => Month(month, inYear, renewals.Where(renewal => renewal.Day.Year == year && renewal.Day.Month == month)))
            .ToList();
        var years = sold.Concat(renewals.Select(renewal => renewal.Day.Year))
            .Append(today.Year)
            .Append(today.Year + 1)
            .Distinct()
            .OrderDescending()
            .ToList();

        return new FinanceReport(year, years, today, totals, months, Forecast(entries, renewals, today, year), rows, Prices());
    }

    /// <summary>Every company, then the sales whose company is gone under the name they carry; who brought the most comes first.</summary>
    /// <param name="shown">The sales of the year, and what is still owed of the others.</param>
    private static List<FinanceCompanyRow> Rows(IReadOnlyList<FinanceCompany> companies, HashSet<Guid> known, List<LedgerEntry> shown, int year)
    {
        var bySeller = shown.ToLookup(entry => entry.CompanyId is { } id && known.Contains(id) ? id : Guid.Empty);
        var own = companies.Select(company =>
            Row(company.Id, company.Name, company.Plan, company.IsActive, bySeller[company.Id], year));
        var gone = bySeller[Guid.Empty]
            .GroupBy(entry => entry.Company.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(sales => Row(null, sales.Key, null, false, sales, year));

        return
        [
            .. own.Concat(gone)
                .OrderByDescending(row => row.Received + row.ToReceive)
                .ThenBy(row => row.Name, StringComparer.OrdinalIgnoreCase),
        ];
    }

    private static FinanceCompanyRow Row(Guid? id, string name, CompanyPlan? plan, bool isActive, IEnumerable<LedgerEntry> shown, int year)
    {
        var byYear = shown.ToLookup(sale => sale.Day.Year == year);
        var sales = byYear[true].ToList();
        var people = sales.Count == 0 ? 0 : sales.Max(sale => sale.People);
        return new FinanceCompanyRow(
            id,
            name,
            plan,
            isActive,
            people,
            sales.Where(sale => sale.Received).Sum(sale => sale.Value),
            sales.Where(sale => !sale.Received).Sum(sale => sale.Value),
            plan is { } bought ? PlanPrices.Of(bought, people)?.Value : null,
            NewestFirst(sales),
            NewestFirst(byYear[false]));
    }

    private static List<FinanceSale> NewestFirst(IEnumerable<LedgerEntry> sales) =>
    [
        .. sales.OrderByDescending(sale => sale.Day)
            .ThenByDescending(sale => sale.At)
            .Select(sale => new FinanceSale(sale.Id, sale.Origin, sale.Day, sale.Value, sale.People, sale.Received, sale.Note, sale.Number)),
    ];

    private static FinanceMonth Month(int month, List<LedgerEntry> inYear, IEnumerable<ExpectedRenewal> renewals)
    {
        var sales = inYear.Where(entry => entry.Day.Month == month).ToList();
        return new FinanceMonth(
            month,
            sales.Count,
            sales.Sum(sale => sale.People),
            sales.Where(sale => sale.Received).Sum(sale => sale.Value),
            sales.Where(sale => !sale.Received).Sum(sale => sale.Value),
            Sum(renewals));
    }

    private static FinanceForecast Forecast(IReadOnlyList<LedgerEntry> entries, IReadOnlyList<ExpectedRenewal> renewals, DateOnly today, int year)
    {
        var start = new DateOnly(today.Year, today.Month, 1);
        var end = start.AddMonths(MonthsAhead);
        var owed = entries.Where(entry => !entry.Received && entry.Day < end).ToList();
        var months = Enumerable.Range(0, MonthsAhead).Select(index =>
        {
            var first = start.AddMonths(index);
            var next = first.AddMonths(1);
            // what is late is still to come: it counts in the month we are in
            var toReceive = owed.Where(entry => entry.Day < next && (index == 0 || entry.Day >= first)).Sum(entry => entry.Value);
            return new ForecastMonth(first.Year, first.Month, toReceive, Sum(renewals.Where(renewal => renewal.Day >= first && renewal.Day < next)));
        }).ToList();

        return new FinanceForecast(months, [.. renewals.Where(renewal => renewal.Day < end || renewal.Day.Year == year)]);
    }

    private static RenewalAmount Sum(IEnumerable<ExpectedRenewal> renewals)
    {
        var amounts = renewals.Select(renewal => renewal.Amount).ToList();
        return new RenewalAmount(amounts.Sum(amount => amount.SameValue), amounts.Sum(amount => amount.SitePrice));
    }

    /// <summary>The site's table as it charges today, a row for each bracket of people.</summary>
    private static List<PriceBracket> Prices() =>
    [
        .. PlanPrices.Brackets.Select(top => new PriceBracket(top,
            Enum.GetValues<CompanyPlan>().ToDictionary(plan => plan, plan => PlanPrices.Of(plan, top)!.Value.Value))),
    ];
}
