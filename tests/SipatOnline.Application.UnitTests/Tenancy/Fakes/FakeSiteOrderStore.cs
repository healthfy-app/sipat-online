using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>
/// The orders, with the same conditions of the real store: each step forward says whether it was this call that took it. The
/// tries of a card are kept here too, as in the real one they are columns of the order.
/// </summary>
internal sealed class FakeSiteOrderStore(TimeProvider? clock = null) : ISiteOrderStore, ICardAttempts
{
    private readonly Dictionary<Guid, SiteOrder> rows = [];

    public SiteOrder Only => rows.Values.Single();

    public IReadOnlyCollection<SiteOrder> All => rows.Values;

    public int Count => rows.Count;

    /// <summary>What happens between an order being read and its try being kept, once: the other click, the other tab.</summary>
    public Func<Task>? Meanwhile { get; set; }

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
    });

    public Task MarkRefundedAsync(Guid id, CancellationToken cancellationToken) => Change(id, order => order with { Status = SiteOrderStatus.Refunded });

    public Task<IReadOnlyList<SiteOrder>> LatestAsync(int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SiteOrder>>([.. rows.Values.OrderByDescending(order => order.CreatedAt).Take(take)]);

    public async Task<bool> BeginAsync(Guid orderId, string? last, PaymentCharge attempt, int most, CancellationToken cancellationToken)
    {
        if (Meanwhile is { } other)
        {
            Meanwhile = null;
            await other();
        }

        var order = rows[orderId];
        if (order.Status != SiteOrderStatus.Pending || order.Charge?.Id != last || order.CardAttempts >= most) return false;
        await Change(orderId, row => row with { Method = PaymentMethod.Card, Charge = attempt, CardAttempts = row.CardAttempts + 1 });
        return true;
    }

    public Task EndAsync(Guid orderId, string chargeId, CancellationToken cancellationToken) =>
        rows[orderId] is { Status: SiteOrderStatus.Pending, Method: PaymentMethod.Card, Charge: { } charge } && charge.Id == chargeId
            ? Change(orderId, row => row with { Charge = charge with { Until = (clock ?? TimeProvider.System).GetUtcNow() } })
            : Task.CompletedTask;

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
