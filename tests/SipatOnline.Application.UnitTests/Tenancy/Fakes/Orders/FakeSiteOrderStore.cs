using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>
/// The orders, with the same conditions of the real store: each step forward says whether it was this call that took it. The
/// tries of a card are kept here too, as in the real one they are columns of the order.
/// </summary>
internal sealed class FakeSiteOrderStore : ISiteOrderStore, ISiteRenewalStore
{
    private readonly Dictionary<Guid, SiteOrder> rows = [];

    public SiteOrder Only => rows.Values.Single();

    public IReadOnlyCollection<SiteOrder> All => rows.Values;

    public int Count => rows.Count;

    /// <summary>What happens between an order being read and its try being kept, once: the other click, the other tab.</summary>
    public Func<Task>? Meanwhile { get; set; }

    /// <summary>An order that was there before the test began.</summary>
    public void Seed(SiteOrder order) => rows.Add(order.Id, order);

    public Task<bool> AddAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        return Task.FromResult(rows.TryAdd(order.Id, order));
    }

    public Task<SiteOrder?> FindAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(rows.GetValueOrDefault(id));

    /// <summary>What happens between the gateway making a charge and the order keeping it, once.</summary>
    public Func<Task>? BeforeCharge { get; set; }

    public async Task<bool> SetChargeAsync(Guid id, string? seen, PaymentMethod method, PaymentCharge charge, CancellationToken cancellationToken)
    {
        if (BeforeCharge is { } other)
        {
            BeforeCharge = null;
            await other();
        }

        return (rows[id].Charge?.Id == seen || rows[id].Charge?.Id == charge.Id) && await Move(id, SiteOrderStatus.Pending, order => order with
        {
            Method = method,
            Charge = charge,
            Entry = charge.Boleto is not null && order.Entry == EntryStatus.None ? EntryStatus.Waiting : order.Entry,
        });
    }

    /// <summary>What happens between a payment being read and the order being marked, once.</summary>
    public Func<Task>? BeforePaid { get; set; }

    public async Task<bool> MarkPaidAsync(Guid id, string? seen, GatewayPayment by, DateTimeOffset at, CancellationToken cancellationToken)
    {
        if (BeforePaid is { } other)
        {
            BeforePaid = null;
            await other();
        }

        var row = rows[id];
        if (row.Charge?.Id != seen || (row.Status != SiteOrderStatus.Pending && row is not { PaidByHand: true, Payment: OrderPaymentStatus.Paid })) return false;
        await Change(id, order => order with
        {
            Status = order.CompanyId is null ? SiteOrderStatus.Paid : SiteOrderStatus.Active,
            PaidAt = order.PaidAt ?? at,
            PaidByHand = false,
            Method = by.Id == seen ? order.Method : by.Method,
            Charge = by.Id == seen ? order.Charge : new PaymentCharge(by.Id, null, null, null),
        });
        return true;
    }

    /// <summary>What happens between an order being read and its company being opened, once.</summary>
    public Func<Task>? BeforeActive { get; set; }

    public async Task<bool> MarkActiveAsync(Guid id, CancellationToken cancellationToken)
    {
        if (BeforeActive is { } other)
        {
            BeforeActive = null;
            await other();
        }

        if (rows[id] is { CompanyId: not null } or not ({ Status: SiteOrderStatus.Paid } or { Status: SiteOrderStatus.Pending, Entry: not EntryStatus.None })) return false;
        await Change(id, order => order with { Status = order.Status == SiteOrderStatus.Paid ? SiteOrderStatus.Active : order.Status });
        return true;
    }

    public Task SetCompanyAsync(Guid id, Guid companyId, string key, DateTimeOffset at, CancellationToken cancellationToken) => Change(id, order => order with
    {
        CompanyId = companyId,
        Buyer = order.Buyer with { Key = key },
        EntryAt = order.Entry == EntryStatus.Waiting ? at : order.EntryAt,
        LetInAt = order.Entry == EntryStatus.Allowed ? at : order.LetInAt,
    });

    public Task MarkRefundedAsync(Guid id, CancellationToken cancellationToken) => Change(id, order => order with { Status = SiteOrderStatus.Refunded });

    public Task<Page<SiteOrder>> PageAsync(SiteOrderFilter filter, PageRequest page, CancellationToken cancellationToken) =>
        Task.FromResult(page.Of<SiteOrder>([.. rows.Values.OrderByDescending(order => order.CreatedAt).Skip(page.Offset).Take(page.Limit)], rows.Count));

    public Task<SiteOrder?> LastOfCompanyAsync(Guid companyId, CancellationToken cancellationToken) =>
        Task.FromResult(rows.Values.Where(order => order.CompanyId == companyId).OrderByDescending(order => order.CreatedAt).FirstOrDefault());

    public Task<IReadOnlyList<SiteOrder>> CountedOfCompanyAsync(Guid companyId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SiteOrder>>([.. rows.Values.Where(order => order.RenewsCompanyId == companyId && order.Previous is not null)]);

    public async Task<bool> KeepPreviousAsync(Guid id, CompanyTerm previous, DateOnly renewedUntil, CancellationToken cancellationToken)
    {
        if (rows[id] is not { IsRenewal: true, Previous: null }) return false;
        await Change(id, order => Keeping(order, previous, renewedUntil));
        return true;
    }

    public Task MovePreviousAsync(SiteOrder renewal, CancellationToken cancellationToken) =>
        Change(renewal.Id, order => Keeping(order, renewal.Previous!, renewal.RenewedAccessUntil));

    private static SiteOrder Keeping(SiteOrder order, CompanyTerm previous, DateOnly? renewedUntil) => order with
    {
        PreviousAccessUntil = previous.Until,
        PreviousPlan = previous.Plan,
        PreviousPeople = previous.People,
        RenewedAccessUntil = renewedUntil,
    };

    public async Task<bool> ForgetPreviousAsync(Guid id, CancellationToken cancellationToken)
    {
        if (rows[id].PreviousPlan is null) return false;
        await Change(id, order => order with { PreviousAccessUntil = null, PreviousPlan = null, PreviousPeople = null, RenewedAccessUntil = null });
        return true;
    }

    public async Task<bool> JoinAsync(Guid id, Guid? seenCompanyId, Guid companyId, string key, CancellationToken cancellationToken)
    {
        if (rows[id] is { IsRenewal: true } or { Status: SiteOrderStatus.Refunded } || rows[id].CompanyId != seenCompanyId) return false;
        await Change(id, order => order with
        {
            RenewsCompanyId = companyId,
            CompanyId = companyId,
            Buyer = order.Buyer with { Key = key },
            Status = order.Status == SiteOrderStatus.Paid ? SiteOrderStatus.Active : order.Status,
        });
        return true;
    }

    public Task Change(Guid id, Func<SiteOrder, SiteOrder> change)
    {
        rows[id] = change(rows[id]);
        return Task.CompletedTask;
    }

    private async Task<bool> Move(Guid id, SiteOrderStatus from, Func<SiteOrder, SiteOrder> change)
    {
        if (rows[id].Status != from) return false;
        await Change(id, change);
        return true;
    }
}
