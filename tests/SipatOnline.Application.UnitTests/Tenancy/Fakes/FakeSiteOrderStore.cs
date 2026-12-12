using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The orders, with the same conditions of the real store: each step forward says whether it was this call that took it.</summary>
internal sealed class FakeSiteOrderStore : ISiteOrderStore
{
    private readonly Dictionary<Guid, SiteOrder> rows = [];

    public SiteOrder Only => rows.Values.Single();

    public int Count => rows.Count;

    public Task AddAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        rows.Add(order.Id, order);
        return Task.CompletedTask;
    }

    public Task<SiteOrder?> FindAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(rows.GetValueOrDefault(id));

    public Task SetChargeAsync(Guid id, PaymentMethod method, PaymentCharge charge, CancellationToken cancellationToken) =>
        Change(id, order => order with { Method = method, Charge = charge });

    public Task<bool> MarkPaidAsync(Guid id, DateTimeOffset at, CancellationToken cancellationToken) =>
        Move(id, SiteOrderStatus.Pending, order => order with { Status = SiteOrderStatus.Paid, PaidAt = at });

    public Task<bool> MarkActiveAsync(Guid id, CancellationToken cancellationToken) =>
        Move(id, SiteOrderStatus.Paid, order => order with { Status = SiteOrderStatus.Active });

    public Task SetCompanyAsync(Guid id, Guid companyId, string key, CancellationToken cancellationToken) =>
        Change(id, order => order with { CompanyId = companyId, Buyer = order.Buyer with { Key = key } });

    public Task MarkRefundedAsync(Guid id, CancellationToken cancellationToken) => Change(id, order => order with { Status = SiteOrderStatus.Refunded });

    public Task<IReadOnlyList<SiteOrder>> LatestAsync(int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SiteOrder>>([.. rows.Values.OrderByDescending(order => order.CreatedAt).Take(take)]);

    private Task Change(Guid id, Func<SiteOrder, SiteOrder> change)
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
