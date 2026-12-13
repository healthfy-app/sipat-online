using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// PicPay charges for the site: by Pix, with the order alone, and by a card typed on the site, when the account has the
/// terms for it (<see cref="PicPayCards"/>). Not by the card page PicPay hosts: it takes no reference of ours and its answer
/// brings none, so a card paid there could not be tied to its order. PicPay has no boleto in this product.
/// </summary>
public sealed class PicPayPaymentGateway(IPaymentAccountStore accounts, PicPayClient picpay, PicPayCards cards, IPaymentPulse pulse,
    IOptions<PicPayOptions> options, TimeProvider clock)
    : IPaymentGateway
{
    private const decimal Cents = 100m;

    /// <summary>How many ids are tried when PicPay already has the first ones, dead: expired or refused before the order kept them.</summary>
    private const int Tries = 3;

    private static readonly PaymentMethod[] Offered = [PaymentMethod.Pix];

    public IReadOnlyList<PaymentMethod> Methods => Offered;

    public async Task<PaymentsState> StateAsync(CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(cancellationToken);
        return new PaymentsState(account is not null, account is { IsTest: true }, account?.Card);
    }

    public async Task<PaymentCharge> ChargeAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        var account = await AccountAsync(cancellationToken);
        try
        {
            var charge = await ChargeAsync(account, order, cancellationToken);
            await pulse.ChargedAsync(cancellationToken);
            return charge;
        }
        catch (PaymentGatewayException)
        {
            // a buyer left without a Pix is what the operation most needs to see
            await pulse.FailedAsync(PaymentFailure.Charge, cancellationToken);
            throw;
        }
    }

    private async Task<PaymentCharge> ChargeAsync(PaymentAccount account, SiteOrder order, CancellationToken cancellationToken)
    {
        for (var tried = 0; tried < Tries; tried++)
        {
            var id = PicPayChargeId.Next(order) ?? throw new PaymentGatewayException("The order was charged too many times.");
            var charge = await MakeAsync(account, id, order, cancellationToken);
            if (charge is not null && charge.State != PaymentState.Ended)
            {
                // counted from PicPay's answer: the order must not take for over a Pix that can still be paid there
                var until = clock.GetUtcNow() + options.Value.PixLifetime;
                return charge.Transactions is [{ Pix.QrCode: { Length: > 0 } code }, ..]
                    ? new PaymentCharge(id, null, null, code, until)
                    : throw new PaymentGatewayException("PicPay answered without the Pix code.");
            }

            order = order with { Charge = new PaymentCharge(id, null, null, null) };
        }

        throw new PaymentGatewayException("PicPay refused every charge of the order.");
    }

    /// <summary>The charge under this id: made now, or the one already there.</summary>
    private async Task<PicPayCharge?> MakeAsync(PaymentAccount account, string id, SiteOrder order, CancellationToken cancellationToken)
    {
        var body = new PicPayPixCharge("GATEWAY", id, PicPayCustomer.Of(order.Buyer),
            [new PicPayPixTransaction(decimal.ToInt32(order.Value * Cents), new PicPayPixTerm((int)options.Value.PixLifetime.TotalSeconds))]);
        try
        {
            return await picpay.SendAsync<PicPayCharge>(account, HttpMethod.Post, "charge/pix", body, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            // an answer that was lost, or a click that came first: the charge may be there, and a second one must not be made
            if (await ReadAsync(account, id, cancellationToken) is { } there) return there;
            throw;
        }
    }

    public PaymentCharge? NextCardCharge(SiteOrder order) =>
        PicPayChargeId.Next(order) is { } id ? new PaymentCharge(id, null, null, null, clock.GetUtcNow() + options.Value.CardHold) : null;

    public async Task<CardAnswer> ChargeCardAsync(SiteOrder order, CardPayment card, CancellationToken cancellationToken) =>
        await accounts.FindAsync(cancellationToken) is { } account
            ? await cards.ChargeAsync(account, order, card, cancellationToken)
            : CardAnswer.Refused(CardRefusal.NotTaken);

    public async Task<GatewayPayment?> FindAsync(string chargeId, CancellationToken cancellationToken)
    {
        // a notice of something else the account sells is not asked about
        if (PicPayChargeId.OrderOf(chargeId) is not { } order || await accounts.FindAsync(cancellationToken) is not { } account) return null;
        return await ReadAsync(account, chargeId, cancellationToken) is { } charge
            ? new GatewayPayment(chargeId, order, charge.Whole / Cents, charge.State, charge.IsPix)
            : null;
    }

    public async Task CancelAsync(string chargeId, CancellationToken cancellationToken) =>
        await picpay.SendAsync<PicPayCharge>(await AccountAsync(cancellationToken), HttpMethod.Post, $"charge/{chargeId}/refund", null, cancellationToken);

    public async Task<bool> IsAuthenticAsync(string? token, CancellationToken cancellationToken) =>
        !string.IsNullOrEmpty(token) && await accounts.FindAsync(cancellationToken) is { } account &&
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(token), Encoding.UTF8.GetBytes(account.NoticeToken));

    public Task<bool> AcceptsAsync(PaymentAccount account, CancellationToken cancellationToken) => picpay.AcceptsAsync(account, cancellationToken);

    private Task<PicPayCharge?> ReadAsync(PaymentAccount account, string chargeId, CancellationToken cancellationToken) =>
        picpay.SendAsync<PicPayCharge>(account, HttpMethod.Get, $"charge/{chargeId}", null, cancellationToken);

    private async Task<PaymentAccount> AccountAsync(CancellationToken cancellationToken) =>
        await accounts.FindAsync(cancellationToken) ?? throw new PaymentGatewayException("There is no payment account.");
}
