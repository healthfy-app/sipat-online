namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The tries to pay an order with a card typed on the site. Each one is kept as the order's charge before the card is
/// charged: whatever becomes of the answer, the server knows which charge to ask the gateway about.
/// </summary>
public interface ICardAttempts
{
    /// <summary>
    /// Keeps the try in the place of the charge the order had (<paramref name="last"/>, or null), and counts it. False when
    /// this call did not take it: the order is no longer waiting, its charge is another by now (two clicks, two tabs), or it
    /// was tried <paramref name="most"/> times already.
    /// </summary>
    Task<bool> BeginAsync(Guid orderId, string? last, PaymentCharge attempt, int most, CancellationToken cancellationToken);

    /// <summary>The try was refused and nothing will be charged under it: the order waits for no answer and may be charged again at once.</summary>
    Task EndAsync(Guid orderId, string chargeId, CancellationToken cancellationToken);
}
