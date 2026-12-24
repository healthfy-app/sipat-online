using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>
/// The changes of a company's last open day have a table of their own. The renewals bought on the site are columns of the
/// orders, and one that reopened its company keeps what the company had (the previous plan) until it is undone.
/// </summary>
public sealed class EfCompanyRenewalHistory(PlatformDbContext db) : ICompanyRenewalHistory
{
    public Task AddAsync(AccessChange change, CancellationToken cancellationToken)
    {
        db.CompanyAccessChanges.Add(new CompanyAccessChangeEntity
        {
            Id = Guid.CreateVersion7(change.At),
            TenantId = change.CompanyId,
            PreviousUntil = change.Before,
            NewUntil = change.After,
            ChangedAt = change.At,
            ActorId = change.Actor,
            Origin = (int)change.Origin,
            Reason = change.Reason,
            IsReopening = change.IsReopening,
        });
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<CompanyRenewal>> SiteRenewalsAsync(Guid companyId, CancellationToken cancellationToken)
    {
        var renewals = await db.SiteOrders.AsNoTracking()
            .Where(item => item.RenewsCompanyId == companyId && item.PreviousPlan != null)
            .Select(item => new { At = item.PaidAt ?? item.EntryAt ?? item.CreatedAt, item.RenewedAccessUntil })
            .ToListAsync(cancellationToken);
        return renewals.Select(item => new CompanyRenewal(item.At, CompanyRenewal.Site, item.RenewedAccessUntil)).ToArray();
    }

    public async Task<IReadOnlyList<AccessChange>> ChangesAsync(Guid companyId, bool reopeningsOnly, int take, CancellationToken cancellationToken)
    {
        var changes = db.CompanyAccessChanges.AsNoTracking().OfCompany(companyId);
        if (reopeningsOnly) changes = changes.Where(item => item.IsReopening);
        return await changes.OrderByDescending(item => item.ChangedAt).ThenByDescending(item => item.Id).Take(take)
            .Select(item => new AccessChange(item.TenantId, item.PreviousUntil, item.NewUntil, item.ChangedAt, item.ActorId, (AccessOrigin)item.Origin,
                item.Reason, item.IsReopening))
            .ToListAsync(cancellationToken);
    }
}
