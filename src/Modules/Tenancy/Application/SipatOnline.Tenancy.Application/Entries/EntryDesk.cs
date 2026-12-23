using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>Who decides on the entries and on what was paid by hand: the operation, on its own address. What it does is recorded.</summary>
public sealed class EntryDesk(OperationDesk operation, TimeProvider clock)
{
    public bool IsOperation => operation.IsAsking;

    public string Actor => operation.Actor;

    /// <summary>The moment of the change, as its record says it.</summary>
    public DateTimeOffset Now => clock.GetUtcNow();

    /// <summary>The change and its record, in one transaction. The record is of the company of the order the change gives back.</summary>
    public Task<Result<SiteOrder>> KeepAsync(Func<CancellationToken, Task<Result<SiteOrder>>> change, string action, CancellationToken cancellationToken) =>
        operation.KeepAsync(
            change,
            (lines, order) => lines.In(order.CompanyId is { } company ? new TenantId(company) : null, action, EntryAuditActions.Subject, order.Id),
            cancellationToken);
}
