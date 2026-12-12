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
    private const int Longest = 500;

    public async Task<Result<PaymentAccountView>> HandleAsync(ConnectPaymentAccountCommand command, CancellationToken cancellationToken)
    {
        if (await door.RefusalAsync(command.Password, cancellationToken) is { } refusal) return Result<PaymentAccountView>.Failure(refusal);
        if (!accounts.CanKeep) return Result<PaymentAccountView>.Failure(PaymentAccountErrors.NoVault);
        if (Clean(command.ClientId) is not { } id || Clean(command.ClientSecret) is not { } secret || Clean(command.NoticeToken) is not { } token)
            return Result<PaymentAccountView>.Failure(PaymentAccountErrors.Invalid);

        var account = new PaymentAccount(id, secret, token, command.Test, clock.GetUtcNow());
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

    /// <summary>What was pasted, without the spaces around it; null when it is empty, too long or not one printable word.</summary>
    private static string? Clean(string? value)
    {
        var text = value?.Trim();
        return text is { Length: > 0 and <= Longest } && text.All(character => character is > ' ' and < '\x7f') ? text : null;
    }
}
