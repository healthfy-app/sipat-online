using SipatOnline.Tenancy.Application.Finance;

namespace SipatOnline.Tenancy.Endpoints.Finance;

/// <summary>The finance report as the page reads it: the plans and the origins by their names, the days as yyyy-MM-dd.</summary>
internal sealed record FinanceAnswer(int Year, IReadOnlyList<int> Years, DateOnly Today, FinanceTotals Totals, IReadOnlyList<FinanceMonth> Months,
    FinanceForecast Forecast, IEnumerable<FinanceCompanyAnswer> Companies, IEnumerable<PriceBracketAnswer> Prices)
{
    public static FinanceAnswer Of(FinanceReport report) => new(report.Year, report.Years, report.Today, report.Totals, report.Months, report.Forecast,
        report.Companies.Select(FinanceCompanyAnswer.Of), report.Prices.Select(PriceBracketAnswer.Of));
}
