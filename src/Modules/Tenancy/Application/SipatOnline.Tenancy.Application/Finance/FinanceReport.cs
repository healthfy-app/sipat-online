namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>
/// What the operation's finance screen shows for a year: the totals, the twelve months, every company with its sales, the
/// months ahead and the site's price table. <see cref="Today"/> is Brasília's, so the page never does the calendar itself.
/// </summary>
public sealed record FinanceReport(
    int Year,
    IReadOnlyList<int> Years,
    DateOnly Today,
    FinanceTotals Totals,
    IReadOnlyList<FinanceMonth> Months,
    FinanceForecast Forecast,
    IReadOnlyList<FinanceCompanyRow> Companies,
    IReadOnlyList<PriceBracket> Prices);
