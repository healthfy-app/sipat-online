using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Contracts;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>The renewals of each company, counted where they are kept: the orders of the site and the changes of the last open day.</summary>
public sealed class EfRenewalCounts(PlatformDbContext db) : IRenewalCounts
{
    public async Task<IReadOnlyDictionary<Guid, int>> ByCompanyAsync(TenantId? only, CancellationToken cancellationToken)
    {
        var times = db.SiteOrders.Renewing().Select(order => order.RenewsCompanyId!.Value)
            .Concat(db.CompanyAccessChanges.Reopening().Select(change => change.TenantId));
        if (only?.Value is { } one) times = times.Where(company => company == one);
        return await times.GroupBy(company => company)
            .Select(group => new { Company = group.Key, Times = group.Count() })
            .ToDictionaryAsync(row => row.Company, row => row.Times, cancellationToken);
    }
}
