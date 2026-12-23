using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>The record of what the operation did to a sale. It belongs to no company: the finance is the platform's own.</summary>
internal static class FinanceAudit
{
    /// <summary>Written before the save, so that the record and the change go to the database together.</summary>
    public static Task WriteSaleChangeAsync(this IAuditTrail audit, ICurrentActor actor, Guid saleId, string action, TimeProvider clock,
        CancellationToken cancellationToken) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? AuditActors.System, null, action, "direct_sale", saleId.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
}
