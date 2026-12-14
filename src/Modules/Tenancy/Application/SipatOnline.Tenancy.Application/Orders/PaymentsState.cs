using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The ways to pay the site has now: the Pix, when there is an account for it, whether that account is of the gateway's test
/// environment, where no money moves, the terms of the card when the site takes one typed on it, and the boleto, which has an
/// account of its own.
/// </summary>
public sealed record PaymentsState(bool Pix, bool Test, CardTerms? Card = null, bool Boleto = false)
{
    /// <summary>Whether there is any way to pay; without one the site sells by quote and by WhatsApp.</summary>
    public bool On => Pix || Boleto;

    public bool Takes(PaymentMethod method) => method switch
    {
        PaymentMethod.Pix => Pix,
        PaymentMethod.Card => Card is not null,
        PaymentMethod.Boleto => Boleto,
        _ => false,
    };
}
