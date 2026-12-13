using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>
/// The operation reads its finance: the sales it wrote down and the ones paid on the site, company by company and month
/// by month, with the renewals it may expect. A demonstration company is no client: neither it nor its sales enter.
/// </summary>
public sealed class GetFinanceReport(ICurrentActor actor, ITenantContext tenantContext, IDirectSaleStore sales, IFinanceQueries finance,
    TimeProvider clock) : IUseCase<GetFinanceReportQuery, FinanceReport>
{
    public async Task<Result<FinanceReport>> HandleAsync(GetFinanceReportQuery query, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<FinanceReport>.Failure(FinanceErrors.Forbidden);

        var everyone = await finance.CompaniesAsync(cancellationToken);
        var demos = everyone.Where(company => company.IsDemo).Select(company => company.Id).ToHashSet();
        var companies = everyone.Where(company => !company.IsDemo).ToList();
        var entries = Ledger.Of(await sales.AllAsync(cancellationToken), await finance.PaidSiteOrdersAsync(cancellationToken))
            .Where(entry => entry.CompanyId is not { } id || !demos.Contains(id))
            .ToList();
        return Result<FinanceReport>.Success(FinanceReportBuilder.Build(companies, entries, FinanceCalendar.Today(clock), query.Year));
    }
}
