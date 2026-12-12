using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>Who charges for SIPAT Online. Each call that the gateway does not answer throws <see cref="PaymentGatewayException"/>.</summary>
public interface IPaymentGateway
{
    /// <summary>The ways to pay it can tie to an order.</summary>
    IReadOnlyList<PaymentMethod> Methods { get; }

    Task<PaymentsState> StateAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Charges the order. Asked again for the same order and the same last charge (two clicks, an answer that was lost), it
    /// gives the charge already made instead of another.
    /// </summary>
    Task<PaymentCharge> ChargeAsync(SiteOrder order, CancellationToken cancellationToken);

    /// <summary>The payment, or null when the gateway does not know it.</summary>
    Task<GatewayPayment?> FindAsync(string chargeId, CancellationToken cancellationToken);

    /// <summary>Takes back a charge nobody paid, so that it cannot be paid any more.</summary>
    Task CancelAsync(string chargeId, CancellationToken cancellationToken);

    /// <summary>Whether a notice carries the secret agreed with the gateway.</summary>
    Task<bool> IsAuthenticAsync(string? token, CancellationToken cancellationToken);

    /// <summary>Whether the gateway lets this account in.</summary>
    Task<bool> AcceptsAsync(PaymentAccount account, CancellationToken cancellationToken);
}
