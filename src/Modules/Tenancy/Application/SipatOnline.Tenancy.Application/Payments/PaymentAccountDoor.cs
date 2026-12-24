using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>Who may change the payment account: the operation, on its own address, with its password again. What it does is recorded.</summary>
public sealed class PaymentAccountDoor(OperationDesk operation, ICurrentActor actor, IOperatorPassword password)
{
    public async Task<DomainError?> RefusalAsync(string? typed, CancellationToken cancellationToken)
    {
        if (!operation.IsAsking) return PaymentAccountErrors.Forbidden;
        return await password.IsRightAsync(actor.UserId, typed, cancellationToken) ? null : PaymentAccountErrors.PasswordWrong;
    }

    /// <summary>The change of the account and its record, in one transaction. What is asked of the gateway stays out of it.</summary>
    public Task<Result<Done>> KeepAsync(Func<CancellationToken, Task> change, string action, CancellationToken cancellationToken) =>
        operation.KeepAsync(change, lines => lines.In(null, action, PaymentAuditActions.Subject, PaymentAuditActions.SiteAccount), cancellationToken);
}
