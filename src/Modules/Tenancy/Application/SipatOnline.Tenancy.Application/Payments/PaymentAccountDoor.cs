using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>Who may change the payment account: the operation, on its own address, with its password again. What it does is recorded.</summary>
public sealed class PaymentAccountDoor(ICurrentActor actor, ITenantContext tenantContext, IOperatorPassword password, IAuditTrail audit, TimeProvider clock)
{
    public async Task<DomainError?> RefusalAsync(string? typed, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return PaymentAccountErrors.Forbidden;
        return await password.IsRightAsync(actor.UserId, typed, cancellationToken) ? null : PaymentAccountErrors.PasswordWrong;
    }

    /// <summary>Written before the save, so that the record and the change go to the database together.</summary>
    public Task WriteAsync(string action, CancellationToken cancellationToken) => audit.WriteAsync(
        new AuditRecord(actor.UserId ?? AuditActors.System, null, action, "payment_account", "site", clock.GetUtcNow()), cancellationToken);
}
