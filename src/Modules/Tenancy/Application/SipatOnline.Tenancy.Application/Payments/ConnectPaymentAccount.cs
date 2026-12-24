using System.Security.Cryptography;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// The operation gives the site the account it charges with. The key is tried at the gateway before it is kept: the site never
/// turns the payments on with an account that does not answer. The notices are the server's to register, after the account is
/// kept, so that the first one finds its token; if that fails the site charges all the same, and asks about each order. The
/// account there was before, which may be another one, is left without ours.
/// </summary>
public sealed class ConnectPaymentAccount(PaymentAccountDoor door, IPaymentAccountStore accounts, IPaymentGateway gateway, IPaymentAccountDesk desk,
    TimeProvider clock)
    : IUseCase<ConnectPaymentAccountCommand, PaymentAccountView>
{
    private const int TokenBytes = 32;

    public async Task<Result<PaymentAccountView>> HandleAsync(ConnectPaymentAccountCommand command, CancellationToken cancellationToken)
    {
        if (await door.RefusalAsync(command.Password, cancellationToken) is { } refusal) return Result<PaymentAccountView>.Failure(refusal);
        if (!accounts.CanKeep) return Result<PaymentAccountView>.Failure(PaymentAccountErrors.NoVault);
        if (PastedWord.Of(command.ApiKey) is not { } key || !PaymentAccount.IsKey(key)) return Result<PaymentAccountView>.Failure(PaymentAccountErrors.Invalid);
        var ways = new PaymentWays(command.Pix, command.Boleto, command.Card, command.DueInDays);
        if (PaymentAccountErrors.Of(ways) is { } wrong) return Result<PaymentAccountView>.Failure(wrong);

        var account = new PaymentAccount(key, Convert.ToHexString(RandomNumberGenerator.GetBytes(TokenBytes)), clock.GetUtcNow(), ways);
        try
        {
            if (!await gateway.AcceptsAsync(account, cancellationToken)) return Result<PaymentAccountView>.Failure(PaymentAccountErrors.Refused);
        }
        catch (PaymentGatewayException)
        {
            return Result<PaymentAccountView>.Failure(SiteOrderErrors.GatewayDown);
        }

        var before = await accounts.FindAsync(cancellationToken);
        await door.KeepAsync(token => accounts.SaveAsync(account, token),
            account.IsTest ? PaymentAuditActions.ConnectedTest : PaymentAuditActions.Connected, cancellationToken);

        // the account is in place: the notices follow it even if the operation closes the page now
        var whatever = CancellationToken.None;
        if (before is not null) await desk.LeaveAsync(before, whatever);
        var standing = await desk.PrepareAsync(account, true, whatever);
        return Result<PaymentAccountView>.Success(PaymentAccountView.Of(true, account, new PaymentPulse(null, account.ConnectedAt, null, null), standing));
    }
}
