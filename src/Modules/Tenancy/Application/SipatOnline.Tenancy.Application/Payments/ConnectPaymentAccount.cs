using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// The operation gives the site the account it charges with. The credentials are tried at the gateway before they are kept:
/// the site never turns the payments on with an account that does not answer.
/// </summary>
public sealed class ConnectPaymentAccount(PaymentAccountDoor door, IPaymentAccountStore accounts, IPaymentGateway gateway, TimeProvider clock)
    : IUseCase<ConnectPaymentAccountCommand, PaymentAccountView>
{
    public async Task<Result<PaymentAccountView>> HandleAsync(ConnectPaymentAccountCommand command, CancellationToken cancellationToken)
    {
        if (await door.RefusalAsync(command.Password, cancellationToken) is { } refusal) return Result<PaymentAccountView>.Failure(refusal);
        if (!accounts.CanKeep) return Result<PaymentAccountView>.Failure(PaymentAccountErrors.NoVault);
        if (PastedWord.Of(command.ClientId) is not { } id || PastedWord.Of(command.ClientSecret) is not { } secret ||
            PastedWord.Of(command.NoticeToken) is not { } token)
        {
            return Result<PaymentAccountView>.Failure(PaymentAccountErrors.Invalid);
        }

        // the card is of the account: the same one typed again, as after a new secret, keeps it; another one starts without
        var card = await accounts.FindAsync(cancellationToken) is { } before && before.ClientId == id && before.IsTest == command.Test ? before.Card : null;
        if (card is not null && (card.Token == secret || card.Token == token)) card = null;
        var account = new PaymentAccount(id, secret, token, command.Test, clock.GetUtcNow(), card);
        try
        {
            if (!await gateway.AcceptsAsync(account, cancellationToken)) return Result<PaymentAccountView>.Failure(PaymentAccountErrors.Refused);
        }
        catch (PaymentGatewayException)
        {
            return Result<PaymentAccountView>.Failure(SiteOrderErrors.GatewayDown);
        }

        await door.WriteAsync(command.Test ? "payment.account.connected_test" : "payment.account.connected", cancellationToken);
        await accounts.SaveAsync(account, cancellationToken);
        return Result<PaymentAccountView>.Success(PaymentAccountView.Of(true, account, new PaymentPulse(null, account.ConnectedAt, null, null)));
    }
}
