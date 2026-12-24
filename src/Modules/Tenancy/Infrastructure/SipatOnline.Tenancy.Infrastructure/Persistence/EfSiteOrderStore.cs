using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

public sealed class EfSiteOrderStore(PlatformDbContext db) : ISiteOrderStore
{
    /// <summary>An order as the application reads it; the finance screen reads the paid ones the same way.</summary>
    internal static readonly Expression<Func<SiteOrderEntity, SiteOrder>> ToOrder = item => new SiteOrder(
        item.Id, item.CreatedAt, (SiteOrderStatus)item.Status, (CompanyPlan)item.Plan, item.People, item.Value,
        new SiteBuyer(item.Cnpj, item.Company, item.Key, item.Name, item.Email, item.Phone), (PaymentMethod)item.Method,
        item.ChargeId == null
            ? null
            : new PaymentCharge(item.ChargeId, item.ChargePageUrl, item.BoletoUrl, item.PixCode, item.ChargeUntil,
                item.BoletoLine == null || item.BoletoDueOn == null ? null : new BoletoSlip(item.BoletoLine, item.BoletoDueOn.Value)),
        item.PaidAt, item.OpenedCompanyId, (EntryStatus)item.Entry, item.EntryAt, item.PaidByHand, item.RenewsCompanyId, item.PreviousAccessUntil,
        (CompanyPlan?)item.PreviousPlan, item.PreviousPeople, item.RenewedAccessUntil, item.PartnerId, item.LetInAt);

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
            // a renewal belongs to its company from the start; any other order, once it opens one
            OpenedCompanyId = order.CompanyId,
            RenewsCompanyId = order.RenewsCompanyId,
            PartnerId = order.PartnerId,
        };
        db.SiteOrders.Add(row);
        if (await db.TrySaveAsync(cancellationToken)) return true;
        db.Entry(row).State = EntityState.Detached;
        return false;
    }

    public Task<SiteOrder?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        One(id).AsNoTracking().Select(ToOrder).SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> SetChargeAsync(Guid id, string? seen, PaymentMethod method, PaymentCharge charge, CancellationToken cancellationToken)
    {
        var (line, dueOn, isBoleto) = (charge.Boleto?.Line, charge.Boleto?.DueOn, charge.Boleto is not null);
        return await One(id).Where(item => item.Status == (int)SiteOrderStatus.Pending && (item.ChargeId == seen || item.ChargeId == charge.Id)).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.Method, (int)method)
            .SetProperty(item => item.ChargeId, charge.Id)
            .SetProperty(item => item.ChargePageUrl, charge.PageUrl)
            .SetProperty(item => item.BoletoUrl, charge.BoletoUrl)
            .SetProperty(item => item.PixCode, charge.PixCode)
            .SetProperty(item => item.BoletoLine, line)
            .SetProperty(item => item.BoletoDueOn, dueOn)
            .SetProperty(item => item.ChargeUntil, charge.Until)
            // what the operation already decided stays, whatever the next charge is
            .SetProperty(item => item.Entry, item => isBoleto && item.Entry == (int)EntryStatus.None ? (int)EntryStatus.Waiting : item.Entry),
            cancellationToken) == 1;
    }

    public async Task<bool> MarkPaidAsync(Guid id, string? seen, GatewayPayment by, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var (another, method) = (by.Id != seen, (int)by.Method);
        return await One(id)
            .Where(item => item.ChargeId == seen && (item.Status == (int)SiteOrderStatus.Pending ||
                (item.PaidByHand && (item.Status == (int)SiteOrderStatus.Paid || item.Status == (int)SiteOrderStatus.Active))))
            .ExecuteUpdateAsync(set => set
                .SetProperty(item => item.Status, item => item.OpenedCompanyId == null ? (int)SiteOrderStatus.Paid : (int)SiteOrderStatus.Active)
                // one marked by hand keeps its day: the sale does not change months because the bank took a while to tell
                .SetProperty(item => item.PaidAt, item => item.PaidAt ?? at)
                .SetProperty(item => item.PaidByHand, false)
                .SetProperty(item => item.ChargeId, by.Id)
                .SetProperty(item => item.Method, item => another ? method : item.Method)
                // the line and the day are of the charge that was there, and it is not the one that was paid
                .SetProperty(item => item.BoletoLine, item => another ? null : item.BoletoLine)
                .SetProperty(item => item.BoletoDueOn, item => another ? null : item.BoletoDueOn), cancellationToken) == 1;
    }

    public async Task<bool> MarkActiveAsync(Guid id, CancellationToken cancellationToken) =>
        await One(id)
            .Where(item => item.OpenedCompanyId == null && (item.Status == (int)SiteOrderStatus.Paid ||
                (item.Status == (int)SiteOrderStatus.Pending && item.Entry != (int)EntryStatus.None)))
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.Status,
                item => item.Status == (int)SiteOrderStatus.Paid ? (int)SiteOrderStatus.Active : item.Status), cancellationToken) == 1;

    public Task SetCompanyAsync(Guid id, Guid companyId, string key, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var since = at.ToUniversalTime();
        return One(id).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.OpenedCompanyId, companyId)
            .SetProperty(item => item.Key, key)
            .SetProperty(item => item.EntryAt, item => item.Entry == (int)EntryStatus.Waiting ? since : item.EntryAt)
            // let in before there was a company, it is born open: this is the first time it comes in
            .SetProperty(item => item.LetInAt, item => item.Entry == (int)EntryStatus.Allowed ? since : item.LetInAt), cancellationToken);
    }

    public Task MarkRefundedAsync(Guid id, CancellationToken cancellationToken) =>
        One(id).ExecuteUpdateAsync(set => set.SetProperty(item => item.Status, (int)SiteOrderStatus.Refunded), cancellationToken);

    public async Task<Page<SiteOrder>> PageAsync(SiteOrderFilter filter, PageRequest page, CancellationToken cancellationToken)
    {
        var found = db.SiteOrders.AsNoTracking()
            .Where(item => !db.Tenants.Any(company => company.Id == item.OpenedCompanyId && company.IsDemo))
            .Matching(filter.Search);
        if (filter.Status is { } status) found = found.Where(item => item.Status == (int)status);
        if (filter.Year is { } year) found = Of(found, year);
        var total = await found.CountAsync(cancellationToken);
        var orders = await found.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
            .Skip(page.Offset).Take(page.Limit).Select(ToOrder).ToListAsync(cancellationToken);
        return page.Of(orders, total);
    }

    /// <summary>The orders of a year, by the day the finance counts each one on.</summary>
    private static IQueryable<SiteOrderEntity> Of(IQueryable<SiteOrderEntity> orders, int year)
    {
        var (first, next) = (new DateOnly(year, 1, 1), new DateOnly(year + 1, 1, 1));
        var (start, end) = (Brasilia.StartOf(first), Brasilia.StartOf(next));
        return orders.Where(item =>
            item.Status == (int)SiteOrderStatus.Pending && item.Entry == (int)EntryStatus.Allowed && item.OpenedCompanyId != null && item.BoletoDueOn != null
                ? item.BoletoDueOn >= first && item.BoletoDueOn < next
                : (item.PaidAt ?? item.CreatedAt) >= start && (item.PaidAt ?? item.CreatedAt) < end);
    }

    private IQueryable<SiteOrderEntity> One(Guid id) => db.SiteOrders.Where(item => item.Id == id);
}
