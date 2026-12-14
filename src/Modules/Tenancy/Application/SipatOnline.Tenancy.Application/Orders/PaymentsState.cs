using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The ways to pay the site has now, as the operation turned each of them on, and whether the account is of the gateway's
/// test environment, where no money moves.
/// </summary>
public sealed record PaymentsState(bool Pix, bool Test, bool Card = false, bool Boleto = false)
{
    /// <summary>Whether there is any way to pay; without one the site sells by quote and by WhatsApp.</summary>
    public bool On => Pix || Card || Boleto;

    public bool Takes(PaymentMethod method) => method switch
    {
        PaymentMethod.Pix => Pix,
        PaymentMethod.Card => Card,
        PaymentMethod.Boleto => Boleto,
        _ => false,
    };
}
