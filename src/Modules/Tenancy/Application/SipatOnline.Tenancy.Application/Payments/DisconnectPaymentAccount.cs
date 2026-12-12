using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The account is forgotten: the site goes back to selling by quote and by WhatsApp.</summary>
public sealed class DisconnectPaymentAccount(PaymentAccountDoor door, IPaymentAccountStore accounts)
    : IUseCase<DisconnectPaymentAccountCommand, PaymentAccountView>
{
    public async Task<Result<PaymentAccountView>> HandleAsync(DisconnectPaymentAccountCommand command, CancellationToken cancellationToken)
    {
        if (await door.RefusalAsync(command.Password, cancellationToken) is { } refusal) return Result<PaymentAccountView>.Failure(refusal);
        await door.WriteAsync("payment.account.disconnected", cancellationToken);
        await accounts.RemoveAsync(cancellationToken);
        return Result<PaymentAccountView>.Success(PaymentAccountView.Of(accounts.CanKeep, null));
    }
}
