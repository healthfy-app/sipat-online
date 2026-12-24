using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>Who charges for SIPAT Online. Each call that the gateway does not answer throws <see cref="PaymentGatewayException"/>.</summary>
public interface IPaymentGateway
{
    Task<PaymentsState> StateAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Charges the order by a Pix, a boleto or a card, as it says: the buyer gets a code, a slip or the gateway's own page to
    /// pay with. A card is only ever typed on that page. Asked again for the same order and the same last charge (two clicks,
    /// an answer that was lost), it gives the charge already made instead of another. A boleto
    /// issued for the order that never reached it is taken back before a Pix or a card takes its place: it could be paid for weeks.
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
