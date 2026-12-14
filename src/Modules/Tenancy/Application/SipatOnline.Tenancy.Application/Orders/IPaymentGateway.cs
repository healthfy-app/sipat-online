using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>Who charges for SIPAT Online. Each call that the gateway does not answer throws <see cref="PaymentGatewayException"/>, but for the card.</summary>
public interface IPaymentGateway
{
    Task<PaymentsState> StateAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Charges the order by a Pix or a boleto, as it says: the buyer gets a code or a slip to pay with. A card typed on the
    /// site is apart (<see cref="ChargeCardAsync"/>). Asked again for the same order and the same last charge (two clicks, an
    /// answer that was lost), it gives the charge already made instead of another.
    /// </summary>
    Task<PaymentCharge> ChargeAsync(SiteOrder order, CancellationToken cancellationToken);

    /// <summary>
    /// The charge a card typed on the site would pay next: its id, and until when the order waits for its answer. Nothing
    /// is asked of the gateway yet: the order keeps the charge first, so that one whose answer is lost is still asked
    /// about. Null when the order cannot be charged any more.
    /// </summary>
    PaymentCharge? NextCardCharge(SiteOrder order);

    /// <summary>
    /// Charges the card, under the charge the order keeps (<see cref="NextCardCharge"/>). It does not throw: a refusal
    /// and a silence are answers. The same charge asked twice is charged once.
    /// </summary>
    Task<CardAnswer> ChargeCardAsync(SiteOrder order, CardPayment card, CancellationToken cancellationToken);

    /// <summary>The payment, or null when the gateway does not know it.</summary>
    Task<GatewayPayment?> FindAsync(string chargeId, CancellationToken cancellationToken);

    /// <summary>
    /// Takes back a charge nobody paid, so that it cannot be paid any more. A boleto leaves the banks' system in its own time:
    /// the gateway takes the request and may still call it waiting for a while.
    /// </summary>
    Task CancelAsync(string chargeId, CancellationToken cancellationToken);

    /// <summary>Whether a notice carries the secret agreed with the gateway.</summary>
    Task<bool> IsAuthenticAsync(string? token, CancellationToken cancellationToken);

    /// <summary>Whether the gateway lets this account in.</summary>
    Task<bool> AcceptsAsync(PaymentAccount account, CancellationToken cancellationToken);
}
