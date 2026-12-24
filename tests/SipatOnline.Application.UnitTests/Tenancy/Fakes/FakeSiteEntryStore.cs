using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Domain.Entries;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The entries of the orders kept by the other store, with the same conditions of the real one.</summary>
internal sealed class FakeSiteEntryStore(FakeSiteOrderStore orders) : ISiteEntryStore
{
    /// <summary>What was asked for last. The choosing itself is of the database.</summary>
    public EntryFilter? Asked { get; private set; }

    public Task<Page<SiteOrder>> PageAsync(EntryFilter filter, PageRequest page, DateOnly today, CancellationToken cancellationToken)
    {
        Asked = filter;
        var found = orders.All.Where(order => order.Entry != EntryStatus.None).OrderByDescending(order => order.CreatedAt).ToList();
        return Task.FromResult(page.Of<SiteOrder>([.. found.Skip(page.Offset).Take(page.Limit)], found.Count));
    }

    /// <summary>One tally for each order, as if no two were alike. A search finds the companies whose name has it.</summary>
    public Task<IReadOnlyList<EntryTally>> TallyAsync(string? search, DateOnly today, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<EntryTally>>([.. orders.All
            .Where(order => order.Entry != EntryStatus.None && order.Buyer.Company.Contains(search ?? "", StringComparison.OrdinalIgnoreCase))
            .Select(order => new EntryTally(order.Entry, order.Status, order.CompanyId is not null, order.IsPaidAfterBlocked,
                order.DueOn < today, 1, order.Value))]);

    public Task<int> CountWaitingAsync(CancellationToken cancellationToken) => Task.FromResult(orders.All.Count(order =>
        order is { Entry: EntryStatus.Waiting, CompanyId: not null, Status: not SiteOrderStatus.Refunded } || order.IsPaidAfterBlocked));

    public Task<SiteOrder?> OfCompanyAsync(Guid companyId, CancellationToken cancellationToken) =>
        Task.FromResult(orders.All.FirstOrDefault(order => order.CompanyId == companyId && !order.IsRenewal && order.Entry != EntryStatus.None));

    /// <summary>What happens between an order being read and its entry being moved, once: the other operator.</summary>
    public Func<Task>? Meanwhile { get; set; }

    public async Task<SiteOrder?> MoveAsync(Guid id, EntryStatus from, EntryStatus to, DateTimeOffset at, CancellationToken cancellationToken)
    {
        await OtherAsync();
        if (await orders.FindAsync(id, cancellationToken) is not { } order || order.Entry != from) return null;
        await orders.Change(id, row => row with { Entry = to, EntryAt = at });
        return await orders.FindAsync(id, cancellationToken);
    }

    public Task KeepLetInAsync(Guid id, DateTimeOffset at, CancellationToken cancellationToken) =>
        orders.Change(id, row => row with { LetInAt = row.LetInAt ?? at });

    public async Task<bool> SayPaymentAsync(Guid id, SiteOrderStatus seen, OrderPaymentStatus payment, DateTimeOffset at, CancellationToken cancellationToken)
    {
        await OtherAsync();
        if (await orders.FindAsync(id, cancellationToken) is not { } order || order.Status != seen) return false;
        if (payment == OrderPaymentStatus.Pending && !order.PaidByHand) return false;
        await orders.Change(id, row => payment switch
        {
            OrderPaymentStatus.Paid => row with
            {
                Status = row.CompanyId is null ? SiteOrderStatus.Paid : SiteOrderStatus.Active,
                PaidByHand = row.PaidByHand || row.PaidAt is null,
                PaidAt = row.PaidAt ?? at,
            },
            OrderPaymentStatus.Refunded => row with { Status = SiteOrderStatus.Refunded },
            _ => row with { Status = SiteOrderStatus.Pending, PaidByHand = false, PaidAt = null },
        });
        return true;
    }

    private async Task OtherAsync()
    {
        if (Meanwhile is not { } other) return;
        Meanwhile = null;
        await other();
    }
}
