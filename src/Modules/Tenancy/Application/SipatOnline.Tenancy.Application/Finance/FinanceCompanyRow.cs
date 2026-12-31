namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>
/// A company in the year: what it paid, what it still owes and the sales behind it. <see cref="People"/> is the biggest
/// sale's, so two payments for the same people do not count them twice. <see cref="SitePrice"/> is what the site's table
/// asks for those people on the company's plan; null with no sale or above the table. <see cref="OtherYears"/> is what it
/// still owes of other years: none of the numbers here counts it, the late ones and the months ahead do. A sale whose
/// company is gone stands under the name it carried, with no <see cref="Id"/>.
/// </summary>
public sealed record FinanceCompanyRow(
    Guid? Id,
    string Name,
    CompanyPlan? Plan,
    bool IsActive,
    int People,
    decimal Received,
    decimal ToReceive,
    decimal? SitePrice,
    IReadOnlyList<FinanceSale> Sales,
    IReadOnlyList<FinanceSale> OtherYears);
