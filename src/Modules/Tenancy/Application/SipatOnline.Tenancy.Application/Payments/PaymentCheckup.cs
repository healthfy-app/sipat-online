using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>Asks the gateway whether the account is still let in, and keeps what it said. Nothing is charged.</summary>
public sealed class PaymentCheckup(IPaymentAccountStore accounts, IPaymentGateway gateway, IPaymentPulse pulse)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (await accounts.FindAsync(cancellationToken) is not { } account) return;
        try
        {
            if (await gateway.AcceptsAsync(account, cancellationToken)) await pulse.AnsweredAsync(cancellationToken);
            else await pulse.FailedAsync(PaymentFailure.Refused, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            await pulse.FailedAsync(PaymentFailure.Silent, cancellationToken);
        }
    }
}
