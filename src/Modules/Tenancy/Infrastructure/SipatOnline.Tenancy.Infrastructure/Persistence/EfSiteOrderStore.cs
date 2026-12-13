using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfSiteOrderStore(PlatformDbContext db) : ISiteOrderStore
{
    /// <summary>An order as the application reads it; the finance screen reads the paid ones the same way.</summary>
    internal static readonly Expression<Func<SiteOrderEntity, SiteOrder>> ToOrder = item => new SiteOrder(
        item.Id, item.CreatedAt, (SiteOrderStatus)item.Status, (CompanyPlan)item.Plan, item.People, item.Value,
        new SiteBuyer(item.Cnpj, item.Company, item.Key, item.Name, item.Email, item.Phone), (PaymentMethod)item.Method,
        item.ChargeId == null ? null : new PaymentCharge(item.ChargeId, item.ChargePageUrl, item.BoletoUrl, item.PixCode, item.ChargeUntil),
        item.PaidAt, item.OpenedCompanyId, item.CardAttempts);

    public async Task<bool> AddAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        var row = new SiteOrderEntity
        {
            Id = order.Id,
            CreatedAt = order.CreatedAt,
            Status = (int)order.Status,
            Plan = (int)order.Plan,
            People = order.People,
            Value = order.Value,
            Cnpj = order.Buyer.Cnpj,
            Company = order.Buyer.Company,
            Key = order.Buyer.Key,
            Name = order.Buyer.Name,
            Email = order.Buyer.Email,
            Phone = order.Buyer.Phone,
            Method = (int)order.Method,
        };
        db.SiteOrders.Add(row);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.Entry(row).State = EntityState.Detached;
            return false;
        }
    }

    public Task<SiteOrder?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        One(id).AsNoTracking().Select(ToOrder).SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> SetChargeAsync(Guid id, string? seen, PaymentMethod method, PaymentCharge charge, CancellationToken cancellationToken) =>
        await One(id).Where(item => item.Status == (int)SiteOrderStatus.Pending && (item.ChargeId == seen || item.ChargeId == charge.Id)).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.Method, (int)method)
            .SetProperty(item => item.ChargeId, charge.Id)
            .SetProperty(item => item.ChargePageUrl, charge.PageUrl)
            .SetProperty(item => item.BoletoUrl, charge.BoletoUrl)
            .SetProperty(item => item.PixCode, charge.PixCode)
            .SetProperty(item => item.ChargeUntil, charge.Until), cancellationToken) == 1;

    public async Task<bool> MarkPaidAsync(Guid id, string? seen, GatewayPayment by, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var (another, method) = (by.Id != seen, (int)(by.IsPix ? PaymentMethod.Pix : PaymentMethod.Card));
        return await One(id).Where(item => item.Status == (int)SiteOrderStatus.Pending && item.ChargeId == seen).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.Status, (int)SiteOrderStatus.Paid)
            .SetProperty(item => item.PaidAt, at)
            .SetProperty(item => item.ChargeId, by.Id)
            .SetProperty(item => item.Method, item => another ? method : item.Method), cancellationToken) == 1;
    }

    public async Task<bool> MarkActiveAsync(Guid id, CancellationToken cancellationToken) =>
        await One(id).Where(item => item.Status == (int)SiteOrderStatus.Paid)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.Status, (int)SiteOrderStatus.Active), cancellationToken) == 1;

    public Task SetCompanyAsync(Guid id, Guid companyId, string key, CancellationToken cancellationToken) =>
        One(id).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.OpenedCompanyId, companyId)
            .SetProperty(item => item.Key, key), cancellationToken);

    public Task MarkRefundedAsync(Guid id, CancellationToken cancellationToken) =>
        One(id).ExecuteUpdateAsync(set => set.SetProperty(item => item.Status, (int)SiteOrderStatus.Refunded), cancellationToken);

    public async Task<IReadOnlyList<SiteOrder>> LatestAsync(int take, CancellationToken cancellationToken) =>
        await db.SiteOrders.AsNoTracking()
            .Where(item => !db.Tenants.Any(company => company.Id == item.OpenedCompanyId && company.IsDemo))
            .OrderByDescending(item => item.CreatedAt)
            .Take(take)
            .Select(ToOrder)
            .ToListAsync(cancellationToken);

    private IQueryable<SiteOrderEntity> One(Guid id) => db.SiteOrders.Where(item => item.Id == id);
}
