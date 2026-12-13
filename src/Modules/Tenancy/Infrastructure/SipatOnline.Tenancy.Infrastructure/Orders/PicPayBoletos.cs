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
    : IBoletoGateway
{
    private const string Open = "status[]=INITIAL&status[]=PENDING_PAYMENT";
    private const string Paid = "status[]=RECEIVED&status[]=PAID";

    internal async Task<bool> IsOnAsync(CancellationToken cancellationToken) => await accounts.FindAsync(cancellationToken) is not null;

    internal async Task<PaymentCharge> IssueAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        var account = await AccountAsync(cancellationToken);
        var own = PicPayChargeId.Next(order) ?? throw new PaymentGatewayException("The order was charged too many times.");
        var dueOn = DueOn(account);
        try
        {
            var boleto = await press.OnceAsync(own, () => IssueAsync(account, own, order, dueOn));
            var slip = new BoletoSlip(boleto.Line!, boleto.DueOn ?? dueOn);
            await pulse.ChargedAsync(cancellationToken);
            return new PaymentCharge(PicPayChargeId.OfBoleto(own, boleto.CorrelationId), null, null, null, Until(slip.DueOn), slip);
        }
        catch (PaymentGatewayException)
        {
            // a buyer left without a boleto is what the operation most needs to see
            await pulse.FailedAsync(PaymentFailure.Charge, cancellationToken);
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

    internal async Task CancelAsync(string chargeId, CancellationToken cancellationToken) =>
        await picpay.CancelAsync(await AccountAsync(cancellationToken),
            PicPayChargeId.BoletoOf(chargeId)?.Boleto ?? throw new PaymentGatewayException("The charge is not a boleto."), cancellationToken);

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
    /// The boleto under this id, with its line: the one already there, or one issued now. It goes on to the end even if the
    /// buyer leaves.
    /// </summary>
    private async Task<PicPayBoleto> IssueAsync(BoletoAccount account, string own, SiteOrder order, DateOnly dueOn)
    {
        if (await LookAsync(account, own) is { } there) return there;
        PicPayBoleto? issued;
        try
        {
            issued = await picpay.IssueAsync(account, PicPayBoletoIssue.Of(order, own, dueOn, options.Value.BoletoGraceDays), CancellationToken.None);
            // the line may come a moment after the boleto
            if (issued.Line is null) issued = await picpay.FindAsync(account, issued.CorrelationId, CancellationToken.None);
        }
        catch (PaymentGatewayException)
        {
            // an answer that was lost: the boleto may be there, and the buyer would hold a second one
            if (await LookAsync(account, own) is { } made) return made;
            throw;
        }

        return issued is { Line: not null } ? issued : throw new PaymentGatewayException("PicPay answered without the line of the boleto.");
    }

    /// <summary>
    /// The boleto the site asked for under this id and that can still be paid. A search that fails finds none: a second boleto,
    /// which nobody sees, does less harm than a buyer without any.
    /// </summary>
    private async Task<PicPayBoleto?> LookAsync(BoletoAccount account, string own)
    {
        try
        {
            var lately = await picpay.ListAsync(account, $"{Open}&created_at[gte]={Written(Today().AddDays(-1))}", CancellationToken.None);
            return lately.FirstOrDefault(boleto => boleto.ExternalId == own && boleto is { State: PaymentState.Waiting, Line: not null });
        }
        catch (PaymentGatewayException)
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
