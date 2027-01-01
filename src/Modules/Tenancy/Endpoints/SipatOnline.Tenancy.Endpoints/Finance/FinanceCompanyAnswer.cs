using SipatOnline.Tenancy.Application.Finance;

namespace SipatOnline.Tenancy.Endpoints.Finance;

/// <summary>A company in the year of the finance page, with its sales and with what it still owes of other years.</summary>
internal sealed record FinanceCompanyAnswer(Guid? Id, string Name, string? Plan, bool IsActive, int People, decimal Received, decimal ToReceive,
    decimal? SitePrice, IEnumerable<FinanceSaleAnswer> Sales, IEnumerable<FinanceSaleAnswer> OtherYears)
{
    public static FinanceCompanyAnswer Of(FinanceCompanyRow company) => new(company.Id, company.Name, company.Plan?.ToString(), company.IsActive, company.People,
        company.Received, company.ToReceive, company.SitePrice, company.Sales.Select(FinanceSaleAnswer.Of), company.OtherYears.Select(FinanceSaleAnswer.Of));
}
