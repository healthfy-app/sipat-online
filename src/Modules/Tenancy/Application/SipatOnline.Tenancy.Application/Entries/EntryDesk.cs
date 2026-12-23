using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>Who decides on the entries and on what was paid by hand: the operation, on its own address. What it does is recorded.</summary>
public sealed class EntryDesk(ICurrentActor actor, ITenantContext tenantContext, IAuditTrail audit, TimeProvider clock)
{
    public bool IsOperation => PlatformOperation.IsAsking(actor, tenantContext);

    public string Actor => actor.UserId ?? AuditActors.System;

    /// <summary>The moment of the change, as its record says it.</summary>
    public DateTimeOffset Now => clock.GetUtcNow();

    /// <summary>Saved with the change itself, at the end of its transaction.</summary>
    public Task WriteAsync(SiteOrder order, string action, CancellationToken cancellationToken) => audit.WriteAsync(
        new AuditRecord(Actor, order.CompanyId is { } company ? new TenantId(company) : null, action, "site_order", order.Id.ToString("D"), clock.GetUtcNow()),
        cancellationToken);
}
