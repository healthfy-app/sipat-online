using Microsoft.AspNetCore.Http;
using SipatOnline.Tenancy.Application.Finance;

namespace SipatOnline.Tenancy.Endpoints.Finance;

/// <summary>The finance report as the page reads it: the plans and the origins by their names, the days as yyyy-MM-dd.</summary>
internal static class FinanceAnswer
{
    public static IResult Of(FinanceReport report) => Results.Ok(new
    {
        report.Year,
        report.Years,
        report.Today,
        report.Totals,
        report.Months,
        report.Forecast,
        Companies = report.Companies.Select(company => new
        {
            company.Id,
            company.Name,
            Plan = company.Plan?.ToString(),
            company.IsActive,
            company.People,
            company.Received,
            company.ToReceive,
            company.SitePrice,
            Sales = company.Sales.Select(sale => new
            {
                sale.Id,
                Origin = sale.Origin.ToString(),
                sale.Day,
                sale.Value,
                sale.People,
                sale.Received,
                sale.Note,
                sale.Number,
            }),
        }),
        Prices = report.Prices.Select(bracket => new
        {
            bracket.Top,
            Values = bracket.Values.ToDictionary(price => price.Key.ToString(), price => price.Value),
        }),
    });
}
