using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Infrastructure.Adapters;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// A card typed on the site, charged at PicPay (charge/authorization) with the token PicPay itself gave to the buyer's
/// browser: the number, the date and the code of the card never come to this server. The id of the charge is the one the
/// order already keeps, and PicPay takes each id once: asked twice, the card is charged once.
/// </summary>
public sealed partial class PicPayCards(PicPayClient picpay, IPaymentPulse pulse, IOptions<PicPayOptions> options, SiteAddress site,
    ILogger<PicPayCards> logger)
{
    private const decimal Cents = 100m;

    internal async Task<CardAnswer> ChargeAsync(PaymentAccount account, SiteOrder order, CardPayment card, CancellationToken cancellationToken)
    {
        // PicPay refuses a card without the buyer, in the forms it takes
        if (order.Charge is not { } attempt || PicPayCustomer.Of(order.Buyer) is not { } customer) return CardAnswer.Refused(CardRefusal.NotTaken);
        var body = new PicPayCardCharge("GATEWAY", attempt.Id, site.Origin, customer, card.Address is { } address ? new PicPayDevice(address) : null,
            [new PicPayCardTransaction("CREDIT", decimal.ToInt32(order.Value * Cents), options.Value.CardStatement,
                new PicPayCard(card.Token, card.Installments, card.Installments > 1 ? "MERCHANT" : "NONE"))]);

        var (charge, none) = await KeptAsync(account, attempt.Id, body, cancellationToken);
        if (charge is null)
        {
            // a card PicPay did not even try is what the operation most needs to see
            await pulse.FailedAsync(PaymentFailure.Charge, cancellationToken);
            return none ? CardAnswer.Refused(CardRefusal.NotTaken) : CardAnswer.Unknown;
        }

        if (charge.State == PaymentState.Paid)
        {
            await pulse.ChargedAsync(cancellationToken);
            return CardAnswer.Paid;
        }

        await pulse.AnsweredAsync(cancellationToken);
        if (charge.State == PaymentState.Waiting) return CardAnswer.Unknown;
        var why = PicPayCardRefusal.Of(charge);
        LogDeclined(logger, PicPayCardRefusal.CodeOf(charge), why);
        return CardAnswer.Refused(why);
    }

    /// <summary>
    /// What PicPay keeps under the id once the card was sent, and whether it said that there is nothing. The charge may not
    /// be in the answer: a request that PicPay refuses may be the second one for a charge it made, and a failure of its own
    /// or a silence may come after the card was charged. Only PicPay itself, asked by the id, tells.
    /// </summary>
    private async Task<(PicPayCharge? Charge, bool None)> KeptAsync(PaymentAccount account, string id, PicPayCardCharge body,
        CancellationToken cancellationToken)
    {
        // an account PicPay does not sign in sends no card: there is nothing to wait for, and the buyer is told at once
        if (!await picpay.IsInAsync(account, cancellationToken)) return (null, true);
        var refused = false;
        try
        {
            if (await picpay.TryAsync<PicPayCharge>(account, "charge/authorization", body, cancellationToken) is { } made) return (made, false);
            refused = true;
        }
        catch (PaymentGatewayException)
        {
            // the card may have been charged all the same
        }

        try
        {
            var kept = await picpay.SendAsync<PicPayCharge>(account, HttpMethod.Get, $"charge/{id}", null, cancellationToken);
            // the id was already of a Pix whose answer was lost before the order kept it: the card was not charged
            if (kept is { IsPix: true }) return (null, true);
            // nothing there after a silence is not a no yet: the charge may still be on its way
            return (kept, kept is null && refused);
        }
        catch (PaymentGatewayException)
        {
            return (null, false);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "O banco recusou o cartão de um pedido do site: código {Code}, lido como {Refusal}.")]
    private static partial void LogDeclined(ILogger logger, string code, CardRefusal refusal);
}
