using System.Globalization;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// PicPay issues the boletos of the site, in a product apart from the Pix and the card. The site's id goes with each one, so
/// that a boleto whose answer was lost is found again and not issued twice; PicPay itself would take the second.
/// </summary>
public sealed class PicPayBoletos(IBoletoAccountStore accounts, PicPayBoletoClient picpay, PicPayBoletoPress press, IBoletoPulse pulse,
    IOptions<PicPayOptions> options, TimeProvider clock)
    : IBoletoGateway, ILooseBoletos
{
    private const string Open = "status[]=INITIAL&status[]=PENDING_PAYMENT";
    private const string Paid = "status[]=RECEIVED&status[]=PAID";

    internal async Task<bool> IsOnAsync(CancellationToken cancellationToken) => await accounts.FindAsync(cancellationToken) is not null;

    internal async Task<PaymentCharge> IssueAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        var account = await AccountAsync(cancellationToken);
        var own = PicPayChargeId.Next(order) ?? throw new PaymentGatewayException("The order was charged too many times.");
        var dueOn = DueOn(account);
        // from here on a buyer who leaves stops nothing: a boleto that was issued is kept by the order it belongs to
        try
        {
            var boleto = await press.OnceAsync(own, account.ClientId, isAgain => IssueAsync(account, own, order, dueOn, isAgain), issued => WithLineAsync(account, issued));
            if (boleto.IsOver) throw new PaymentGatewayException("The banks did not take the boleto.");
            var slip = new BoletoSlip(boleto.Line ?? throw new PaymentGatewayException("PicPay has not given the line of the boleto yet."), boleto.DueOn ?? dueOn);
            await pulse.ChargedAsync(CancellationToken.None);
            return new PaymentCharge(PicPayChargeId.OfBoleto(own, boleto.CorrelationId), null, null, null, Until(slip.DueOn), slip);
        }
        catch (PaymentGatewayException)
        {
            // a buyer left without a boleto is what the operation most needs to see
            await pulse.FailedAsync(PaymentFailure.Charge, CancellationToken.None);
            throw;
        }
    }

    /// <summary>The payment of a boleto, or null when the charge is not a boleto of the site's.</summary>
    internal async Task<GatewayPayment?> FindAsync(string chargeId, CancellationToken cancellationToken)
    {
        if (PicPayChargeId.BoletoOf(chargeId) is not { } ids || await accounts.FindAsync(cancellationToken) is not { } account ||
            await picpay.FindAsync(account, ids.Boleto, cancellationToken) is not { } boleto)
        {
            return null;
        }

        // another boleto of the account, under an id put together by somebody else
        return boleto.ExternalId is { } external && external != ids.Own
            ? null
            : new GatewayPayment(chargeId, PicPayChargeId.OrderOf(ids.Own), boleto.Whole, boleto.State, PaymentMethod.Boleto);
    }

    internal async Task CancelAsync(string chargeId, CancellationToken cancellationToken)
    {
        var (own, boleto) = PicPayChargeId.BoletoOf(chargeId) ?? throw new PaymentGatewayException("The charge is not a boleto.");
        await picpay.CancelAsync(await AccountAsync(cancellationToken), boleto, cancellationToken);
        press.Leave(own, boleto);
    }

    public bool IsAsked(SiteOrder order) => PicPayChargeId.Next(order) is { } own && press.IsAsked(own);

    /// <summary>With no account, or with another, nothing can be taken back any more: the buyer is not held by a boleto nobody here can reach.</summary>
    public async Task<bool> TakeBackAsync(SiteOrder order, string? paidBy = null) =>
        await accounts.FindAsync(CancellationToken.None) is not { } account ||
        await press.ClearAsync(order, account.ClientId, paidBy, (own, boleto) => LeaveAsync(account, own, boleto));

    public Task<bool> AcceptsAsync(BoletoAccount account, CancellationToken cancellationToken) => picpay.AcceptsAsync(account, cancellationToken);

    public async Task<IReadOnlyList<string>> PaidSinceAsync(DateOnly day, CancellationToken cancellationToken)
    {
        var paid = await picpay.ListAsync(await AccountAsync(cancellationToken), $"{Paid}&payment_at[gte]={Written(day)}", cancellationToken);
        // the account may issue boletos for other things too: those are not the site's
        return [.. paid.Where(boleto => boleto.State == PaymentState.Paid && PicPayChargeId.OrderOf(boleto.ExternalId) is not null)
            .Select(boleto => PicPayChargeId.OfBoleto(boleto.ExternalId!, boleto.CorrelationId))];
    }

    public async Task<byte[]?> FileAsync(string chargeId, CancellationToken cancellationToken) =>
        PicPayChargeId.BoletoOf(chargeId) is { } ids
            ? await picpay.FileAsync(await AccountAsync(cancellationToken), ids.Boleto, cancellationToken)
            : null;

    /// <summary>
    /// The boleto under this id: the one already there, or one issued now. Each one shows up in the bank of the company it is
    /// in the name of, so one that was asked for before (<paramref name="isAgain"/>) is only issued after PicPay says that it
    /// is not there.
    /// </summary>
    private async Task<PicPayBoleto> IssueAsync(BoletoAccount account, string own, SiteOrder order, DateOnly dueOn, bool isAgain)
    {
        if (await LookAsync(account, own, isAgain) is { } there) return there;
        try
        {
            return await picpay.IssueAsync(account, PicPayBoletoIssue.Of(order, own, dueOn, options.Value.BoletoGraceDays), CancellationToken.None);
        }
        catch (PaymentGatewayException)
        {
            // an answer that was lost: the boleto may be there, and the buyer would hold a second one
            if (await LookAsync(account, own, false) is { } made) return made;
            throw;
        }
    }

    /// <summary>Takes back a boleto that never reached its order, looked for first when nobody knows whether it was issued.</summary>
    private async Task<PicPayBoletoLeave> LeaveAsync(BoletoAccount account, string own, PicPayBoleto? boleto)
    {
        var isKnown = boleto is not null;
        try
        {
            boleto ??= await LookAsync(account, own, true);
            if (boleto is null) return PicPayBoletoLeave.None;
            isKnown = true;
            try
            {
                await picpay.CancelAsync(account, boleto.CorrelationId, CancellationToken.None);
                return PicPayBoletoLeave.Taken(boleto.CorrelationId);
            }
            catch (PaymentGatewayException)
            {
                // one that ended by itself is not taken back, and nobody can pay it
                return await picpay.FindAsync(account, boleto.CorrelationId, CancellationToken.None) is { IsOver: true } ? PicPayBoletoLeave.None : PicPayBoletoLeave.Stays;
            }
        }
        catch (PaymentGatewayException)
        {
            return isKnown ? PicPayBoletoLeave.Stays : PicPayBoletoLeave.Unknown;
        }
    }

    /// <summary>
    /// The boleto with the line to pay it, which may come a moment after it. The boleto is read again for a few seconds; when
    /// that is not enough the buyer is asked to try again, and finds this same boleto. One that ended never gets a line.
    /// </summary>
    private async Task<PicPayBoleto> WithLineAsync(BoletoAccount account, PicPayBoleto boleto)
    {
        for (var tried = 0; boleto is { Line: null, IsOver: false } && tried < options.Value.BoletoLineTries; tried++)
        {
            if (tried > 0) await Task.Delay(options.Value.BoletoLineEvery);
            boleto = await picpay.FindAsync(account, boleto.CorrelationId, CancellationToken.None) ?? boleto;
        }

        return boleto;
    }

    /// <summary>
    /// The boleto the site asked for under this id and that can still be paid, its line there or not. When the search fails,
    /// a first boleto goes on as if there were none; one that may already be there (<paramref name="isSure"/>) does not.
    /// </summary>
    private async Task<PicPayBoleto?> LookAsync(BoletoAccount account, string own, bool isSure)
    {
        try
        {
            var lately = await picpay.ListAsync(account, $"{Open}&created_at[gte]={Written(Today().AddDays(-options.Value.BoletoLookBackDays))}", CancellationToken.None);
            return lately.FirstOrDefault(boleto => boleto.ExternalId == own && boleto.State == PaymentState.Waiting && !press.IsGone(boleto.CorrelationId));
        }
        catch (PaymentGatewayException) when (!isSure)
        {
            return null;
        }
    }

    /// <summary>The day a boleto issued now falls due: one that would fall on a weekend goes to the Monday, as the banks count it.</summary>
    private DateOnly DueOn(BoletoAccount account)
    {
        var day = Today().AddDays(account.DueInDays);
        return day.DayOfWeek switch
        {
            DayOfWeek.Saturday => day.AddDays(2),
            DayOfWeek.Sunday => day.AddDays(1),
            _ => day,
        };
    }

    /// <summary>When the boleto can no longer be paid: the end of its last day, in Brasília.</summary>
    private DateTimeOffset Until(DateOnly dueOn) =>
        new DateTimeOffset(dueOn.AddDays(options.Value.BoletoGraceDays + 1).ToDateTime(TimeOnly.MinValue), Brasilia.Offset).ToUniversalTime();

    private DateOnly Today() => DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(Brasilia.Offset).DateTime);

    private static string Written(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private async Task<BoletoAccount> AccountAsync(CancellationToken cancellationToken) =>
        await accounts.FindAsync(cancellationToken) ?? throw new PaymentGatewayException("There is no account for the boletos.");
}
