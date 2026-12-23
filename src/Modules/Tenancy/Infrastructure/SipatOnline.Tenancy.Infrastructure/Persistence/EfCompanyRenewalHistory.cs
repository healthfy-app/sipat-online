using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>
/// The renewals are columns of the orders, and one that reopened its company keeps what the company had (the previous
/// plan) until it is undone. The changes of the last open day are the company's audit records.
/// </summary>
public sealed class EfCompanyRenewalHistory(PlatformDbContext db) : ICompanyRenewalHistory
{
    public async Task<IReadOnlyList<CompanyRenewal>> SiteRenewalsAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var renewals = await db.SiteOrders.AsNoTracking()
            .Where(item => item.RenewsCompanyId == companyId && item.PreviousPlan != null)
            .Select(item => new { At = item.PaidAt ?? item.EntryAt ?? item.CreatedAt, item.RenewedAccessUntil })
            .ToListAsync(cancellationToken);
        return renewals.Select(item => new CompanyRenewal(item.At, CompanyRenewal.Site, item.RenewedAccessUntil)).ToArray();
    }

    public async Task<IReadOnlyList<CompanyAccessChange>> ChangesAsync(Guid companyId, bool reopeningsOnly, int take, CancellationToken cancellationToken)
    {
        var records = db.AuditEntries.AsNoTracking().OfCompany(companyId).Where(item => item.Action == CompanyAccess.ChangedAction);
        if (reopeningsOnly) records = records.Where(item => item.Detail != null && item.Detail.EndsWith(CompanyAccess.ReopeningMark));
        return await records.OrderByDescending(item => item.OccurredAt).Take(take)
            .Select(item => new CompanyAccessChange(item.OccurredAt, item.Detail ?? string.Empty))
            .ToListAsync(cancellationToken);
    }
}
