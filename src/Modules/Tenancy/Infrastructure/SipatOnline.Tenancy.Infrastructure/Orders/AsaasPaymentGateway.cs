using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// Asaas charges for the site: the Pix and the boleto are paid with what our page shows, and the card on Asaas's own page, so
/// that no card number ever passes through here. Each charge names its order, and the order's charges are looked for before
/// another is made: an answer that was lost does not become a second charge.
/// </summary>
public sealed class AsaasPaymentGateway(IPaymentAccountStore accounts, AsaasClient asaas, OrderTurns turns, IPaymentPulse pulse,
    IOptions<AsaasOptions> options, TimeProvider clock)
    : IPaymentGateway, IBoletoGateway, ILooseCharges
{
    private const string ChargeIdStart = "pay_";
    private const int PageSize = 100;

    /// <summary>The pages of paid charges gone over in one round: more than the site sells in the days it looks back.</summary>
    private const int MostPages = 10;

    public async Task<PaymentsState> StateAsync(CancellationToken cancellationToken) =>
        await accounts.FindAsync(cancellationToken) is { Ways: var ways } account
            ? new PaymentsState(ways.Pix, account.IsTest, ways.Card, ways.Boleto)
            : new PaymentsState(false, false);

    public async Task<PaymentCharge> ChargeAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        var account = await AccountAsync(cancellationToken);
        try
        {
            // from here on a buyer who leaves stops nothing: a charge that was made is kept by the order it belongs to
            var made = await turns.TakeAsync(order.Id, () => MakeAsync(account, order), cancellationToken);
            // the line of a boleto may take seconds to come: nobody waits at the order's turn for it
            var charge = await ReadyAsync(account, order.Method, made);
            await pulse.ChargedAsync(CancellationToken.None);
            return charge;
        }
        catch (PaymentGatewayException)
        {
            // a buyer left without a way to pay is what the operation most needs to see
            await pulse.FailedAsync(PaymentFailure.Charge, CancellationToken.None);
            throw;
        }
    }

    public async Task<GatewayPayment?> FindAsync(string chargeId, CancellationToken cancellationToken) =>
        await accounts.FindAsync(cancellationToken) is { } account && await ReadAsync(account, chargeId, cancellationToken) is { Id: { } id } payment
            ? new GatewayPayment(id, payment.OrderId, payment.Value, payment.State, payment.Method)
            : null;

    public async Task CancelAsync(string chargeId, CancellationToken cancellationToken) =>
        await DeleteAsync(await AccountAsync(cancellationToken), chargeId, cancellationToken);

    public async Task<bool> IsAuthenticAsync(string? token, CancellationToken cancellationToken) =>
        !string.IsNullOrEmpty(token) && await accounts.FindAsync(cancellationToken) is { } account &&
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(token), Encoding.UTF8.GetBytes(account.NoticeToken));

    public Task<bool> AcceptsAsync(PaymentAccount account, CancellationToken cancellationToken) => asaas.AcceptsAsync(account, cancellationToken);

    public async Task<IReadOnlyList<string>> PaidSinceAsync(DateOnly day, CancellationToken cancellationToken)
    {
        var account = await AccountAsync(cancellationToken);
        List<string> paid = [];
        for (var page = 0; page < MostPages; page++)
        {
            var found = await asaas.SendAsync<AsaasPage<AsaasPayment>>(account, HttpMethod.Get,
                $"payments?paymentDate%5Bge%5D={day:yyyy-MM-dd}&limit={PageSize}&offset={page * PageSize}", null, cancellationToken);
            // the account may charge for other things too: those are not the site's
            paid.AddRange((found?.Data ?? []).Where(payment => payment is { Id: not null, OrderId: not null, State: PaymentState.Paid }).Select(payment => payment.Id!));
            if (found is not { HasMore: true }) break;
        }

        return paid;
    }

    public async Task<byte[]?> FileAsync(string chargeId, CancellationToken cancellationToken) =>
        await ReadAsync(await AccountAsync(cancellationToken), chargeId, cancellationToken) is { } payment
            ? await asaas.FileAsync(payment.BankSlipUrl, cancellationToken)
            : null;

    public async Task TakeBackAsync(SiteOrder order, string? but)
    {
        if (await accounts.FindAsync(CancellationToken.None) is not { } account) return;
        await turns.TakeAsync(order.Id, async () =>
        {
            try
            {
                foreach (var payment in await OpenAsync(account, order.Id))
                {
                    if (payment.Id != but) await TryDeleteAsync(account, payment.Id!);
                }
            }
            catch (PaymentGatewayException)
            {
                // the client logs it; one that is paid later makes the alarm ring
            }

            return true;
        }, CancellationToken.None);
    }

    /// <summary>The charge of the order at Asaas, by the way it asks to pay: the one already there, or one made now. It always has an id and a day.</summary>
    private async Task<AsaasPayment> MakeAsync(PaymentAccount account, SiteOrder order)
    {
        var type = AsaasPayment.TypeOf(order.Method);
        var today = Today();
        var dueOn = DueOn(account, order.Method, today);
        var open = await OpenAsync(account, order.Id);
        foreach (var payment in open.Where(payment => IsInTheWay(payment, order))) await DeleteAsync(account, payment.Id!, CancellationToken.None);

        var made = open.FirstOrDefault(payment => payment.BillingType == type && payment.Value == order.Value && payment.Id != order.Charge?.Id && payment.DueDate >= today)
            ?? await asaas.SendAsync<AsaasPayment>(account, HttpMethod.Post, "payments", new AsaasCharge(await CustomerAsync(account, order), type, order.Value, dueOn,
                $"SIPAT Online: plano {order.Plan}, até {order.People} pessoas. Pedido {order.Number}.", Reference(order.Id),
                order.Method == PaymentMethod.Boleto ? options.Value.BoletoGraceDays : null), CancellationToken.None);
        Required(made?.Id);
        return made! with { DueDate = made.DueDate ?? dueOn };
    }

    /// <summary>The charge with what the buyer pays it with: the code of a Pix, the line of a boleto or the page that takes the card.</summary>
    private async Task<PaymentCharge> ReadyAsync(PaymentAccount account, PaymentMethod method, AsaasPayment made)
    {
        var (id, dueOn) = (made.Id!, made.DueDate!.Value);
        return method switch
        {
            PaymentMethod.Pix => await PixAsync(account, id),
            PaymentMethod.Boleto => await BoletoAsync(account, id, dueOn),
            _ => new PaymentCharge(id, Required(made.InvoiceUrl), null, null, EndOf(dueOn)),
        };
    }

    /// <summary>
    /// What must not be left to be paid beside the new charge: the one the order holds, once the site no longer offers it, and a
    /// boleto that never reached the order, when it is to be paid in another way.
    /// </summary>
    private bool IsInTheWay(AsaasPayment payment, SiteOrder order) => payment.Id == order.Charge?.Id
        ? order.Charge!.IsOverAt(clock.GetUtcNow())
        : payment.BillingType == AsaasPayment.Boleto && order.Method != PaymentMethod.Boleto;

    private async Task<PaymentCharge> PixAsync(PaymentAccount account, string id)
    {
        var code = await asaas.SendAsync<AsaasPixCode>(account, HttpMethod.Get, $"payments/{id}/pixQrCode", null, CancellationToken.None);
        var until = clock.GetUtcNow() + options.Value.PixLifetime;
        // an account without a Pix key of its own gets a code that only lasts until the end of the day
        if (DateTime.TryParseExact(code?.ExpirationDate, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var ends))
        {
            var end = new DateTimeOffset(ends, Brasilia.Offset).ToUniversalTime();
            if (end < until) until = end;
        }

        return new PaymentCharge(id, null, null, Required(code?.Payload), until);
    }

    /// <summary>The boleto with the line to pay it, which may come a moment after it. When it does not, the next click finds this same boleto.</summary>
    private async Task<PaymentCharge> BoletoAsync(PaymentAccount account, string id, DateOnly dueOn)
    {
        for (var tried = 1; ; tried++)
        {
            try
            {
                var line = await asaas.SendAsync<AsaasBoletoLine>(account, HttpMethod.Get, $"payments/{id}/identificationField", null, CancellationToken.None);
                return new PaymentCharge(id, null, null, null, EndOf(dueOn.AddDays(options.Value.BoletoGraceDays)), new BoletoSlip(Required(line?.IdentificationField), dueOn));
            }
            catch (PaymentGatewayException) when (tried < options.Value.BoletoLineTries)
            {
                await Task.Delay(options.Value.BoletoLineEvery);
            }
        }
    }

    /// <summary>Who pays the order. Each order has its own: the same CNPJ may buy again under another name or e-mail.</summary>
    private async Task<string> CustomerAsync(PaymentAccount account, SiteOrder order)
    {
        var reference = Reference(order.Id);
        var known = await asaas.SendAsync<AsaasPage<AsaasThing>>(account, HttpMethod.Get, $"customers?externalReference={reference}&limit=1", null, CancellationToken.None);
        if (known?.Data is [{ Id: { } there }, ..]) return there;
        var made = await asaas.SendAsync<AsaasThing>(account, HttpMethod.Post, "customers", new AsaasCustomer(order.Buyer.Company, order.Buyer.Cnpj,
            order.Buyer.Email, reference, NotificationDisabled: true), CancellationToken.None);
        return Required(made?.Id);
    }

    /// <summary>The charges of the order that somebody could still pay.</summary>
    private async Task<IReadOnlyList<AsaasPayment>> OpenAsync(PaymentAccount account, Guid order)
    {
        var found = await asaas.SendAsync<AsaasPage<AsaasPayment>>(account, HttpMethod.Get, $"payments?externalReference={Reference(order)}&limit={PageSize}", null,
            CancellationToken.None);
        return [.. (found?.Data ?? []).Where(payment => payment is { Id: not null, IsOpen: true } && payment.OrderId == order)];
    }

    /// <summary>A charge of Asaas, or null for an id that is not one, as that of an order charged by the gateway there was before.</summary>
    private async Task<AsaasPayment?> ReadAsync(PaymentAccount account, string chargeId, CancellationToken cancellationToken) =>
        IsChargeId(chargeId) ? await asaas.SendAsync<AsaasPayment>(account, HttpMethod.Get, $"payments/{chargeId}", null, cancellationToken) : null;

    private async Task DeleteAsync(PaymentAccount account, string chargeId, CancellationToken cancellationToken)
    {
        if (!IsChargeId(chargeId)) throw new PaymentGatewayException("The charge is not one of Asaas.");
        try
        {
            await asaas.SendAsync<AsaasThing>(account, HttpMethod.Delete, $"payments/{chargeId}", null, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            // one that was already deleted is refused too, and nobody can pay it
            if (await ReadAsync(account, chargeId, cancellationToken) is not { State: PaymentState.Ended }) throw;
        }
    }

    private async Task TryDeleteAsync(PaymentAccount account, string chargeId)
    {
        try
        {
            await DeleteAsync(account, chargeId, CancellationToken.None);
        }
        catch (PaymentGatewayException)
        {
            // the client logs it, and the others still have to go
        }
    }

    /// <summary>The day the charge falls due. A boleto that would fall on a weekend goes to the Monday, as the banks count it.</summary>
    private DateOnly DueOn(PaymentAccount account, PaymentMethod method, DateOnly today)
    {
        if (method == PaymentMethod.Pix) return today.AddDays(1);
        if (method == PaymentMethod.Card) return today.AddDays(options.Value.CardDays);
        var day = today.AddDays(account.Ways.DueInDays);
        return day.DayOfWeek switch
        {
            DayOfWeek.Saturday => day.AddDays(2),
            DayOfWeek.Sunday => day.AddDays(1),
            _ => day,
        };
    }

    /// <summary>The end of a day in Brasília.</summary>
    private static DateTimeOffset EndOf(DateOnly day) => new DateTimeOffset(day.AddDays(1).ToDateTime(TimeOnly.MinValue), Brasilia.Offset).ToUniversalTime();

    private DateOnly Today() => DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(Brasilia.Offset).DateTime);

    private static string Reference(Guid order) => order.ToString("D");

    private static bool IsChargeId(string chargeId) =>
        chargeId.StartsWith(ChargeIdStart, StringComparison.Ordinal) && chargeId.All(character => char.IsAsciiLetterOrDigit(character) || character == '_');

    private static string Required(string? value) =>
        string.IsNullOrWhiteSpace(value) ? throw new PaymentGatewayException("Asaas answered without what was asked.") : value;

    private async Task<PaymentAccount> AccountAsync(CancellationToken cancellationToken) =>
        await accounts.FindAsync(cancellationToken) ?? throw new PaymentGatewayException("There is no payment account.");
}
