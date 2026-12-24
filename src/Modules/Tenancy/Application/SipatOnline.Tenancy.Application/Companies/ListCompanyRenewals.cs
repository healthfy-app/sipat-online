using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// For the operation only: each time a company was opened again (the site's renewals and the operation's reopenings, the
/// same ones the list of companies counts), and the latest changes of its last open day. The purchase that opened the
/// company is not a renewal.
/// </summary>
public sealed class ListCompanyRenewals(ICurrentActor actor, ITenantContext tenantContext, ICompanyRenewalHistory history)
    : IUseCase<ListCompanyRenewalsQuery, CompanyRenewals>
{
    /// <summary>How many of the latest changes the summary of the company shows.</summary>
    public const int LatestChanges = 5;

    /// <summary>More reopenings than a company has in its life: the list is never cut in practice.</summary>
    private const int MostReopenings = 200;

    public async Task<Result<CompanyRenewals>> HandleAsync(ListCompanyRenewalsQuery query, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<CompanyRenewals>.Failure(TenancyErrors.AccessForbidden);

        var site = await history.SiteRenewalsAsync(query.CompanyId, cancellationToken);
        var reopenings = await history.ChangesAsync(query.CompanyId, reopeningsOnly: true, MostReopenings, cancellationToken);
        var latest = await history.ChangesAsync(query.CompanyId, reopeningsOnly: false, LatestChanges, cancellationToken);
        var renewals = site
            .Concat(reopenings.Select(change => new CompanyRenewal(change.At, CompanyRenewal.Operation, change.After)))
            .OrderByDescending(renewal => renewal.At)
            .ToArray();
        return Result<CompanyRenewals>.Success(new CompanyRenewals(renewals, [.. latest.Select(change => new CompanyAccessChange(change.At, change.Before, change.After, change.From))]));
    }
}
