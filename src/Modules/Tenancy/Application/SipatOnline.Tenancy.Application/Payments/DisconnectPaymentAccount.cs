using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// The account is forgotten: the site goes back to selling by quote and by WhatsApp. What was already charged can still be
/// paid, but the server has nobody to ask about it any more: the operation says by hand which orders were paid.
/// </summary>
public sealed class DisconnectPaymentAccount(PaymentAccountDoor door, IPaymentAccountStore accounts, IPaymentAccountDesk desk)
    : IUseCase<DisconnectPaymentAccountCommand, PaymentAccountView>
{
    public async Task<Result<PaymentAccountView>> HandleAsync(DisconnectPaymentAccountCommand command, CancellationToken cancellationToken)
    {
        if (await door.RefusalAsync(command.Password, cancellationToken) is { } refusal) return Result<PaymentAccountView>.Failure(refusal);

        var account = await accounts.FindAsync(cancellationToken);
        await door.WriteAsync("payment.account.disconnected", cancellationToken);
        await accounts.RemoveAsync(cancellationToken);
        // the account is gone from here: its notices go too, even if the operation closes the page now
        if (account is not null) await desk.LeaveAsync(account, CancellationToken.None);
        return Result<PaymentAccountView>.Success(PaymentAccountView.Of(accounts.CanKeep, null));
    }
}
