using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// Sees that each boleto is issued once by this server: PicPay takes two with the same id of the site's, so of two clicks
/// that come together the second waits for the boleto of the first. One that failed may be asked again, and whoever issues it
/// is told that it is not the first time: the answer may have been lost, and the boleto be there. It also knows which ones
/// never reached their order, to be taken back before the buyer pays in another way.
/// </summary>
public sealed class PicPayBoletoPress(IOptions<PicPayOptions> options, TimeProvider clock)
{
    private readonly Lock door = new();

    /// <summary>The boletos by the site's id.</summary>
    private readonly Dictionary<string, PicPayBoletoSheet> sheets = new(StringComparer.Ordinal);

    /// <summary>The ones taken back here, by PicPay's id: it goes on listing them as waiting until the banks know.</summary>
    private readonly Dictionary<Guid, DateTimeOffset> gone = [];

    /// <summary>
    /// The boleto under this id, issued once, and read by each who asks until it has its line. One that comes back without it
    /// stays loose; one that ended is forgotten, so that the next click issues another.
    /// </summary>
    internal async Task<PicPayBoleto> OnceAsync(string own, string account, Func<bool, Task<PicPayBoleto>> issue, Func<PicPayBoleto, Task<PicPayBoleto>> read)
    {
        PicPayBoletoSheet sheet;
        Lazy<Task<PicPayBoleto>> asked;
        lock (door)
        {
            Forget();
            if (!sheets.TryGetValue(own, out var there) || (there.Account != account && there.IsFree))
                sheets[own] = there = new PicPayBoletoSheet(account, clock.GetUtcNow());
            if (there.IsLeaving) throw new PaymentGatewayException("The boleto is being taken back.");
            (sheet, asked) = (there, there.Ask(issue));
            sheet.Readers++;
        }

        try
        {
            var boleto = await read(await asked.Value);
            lock (door)
            {
                if (boleto.IsOver) Remove(own, sheet);
                else if (boleto.Line is not null) sheet.GivenAt = clock.GetUtcNow();
            }

            return boleto;
        }
        catch
        {
            lock (door) sheet.Drop(asked);
            throw;
        }
        finally
        {
            lock (door) sheet.Readers--;
        }
    }

    /// <summary>Whether a boleto under this id was asked for, whatever came of it.</summary>
    internal bool IsAsked(string own)
    {
        lock (door) return sheets.ContainsKey(own);
    }

    /// <summary>Whether this boleto was taken back here.</summary>
    internal bool IsGone(Guid boleto)
    {
        lock (door) return gone.ContainsKey(boleto);
    }

    /// <summary>A boleto that was taken back by its order: there is nothing more to do about it.</summary>
    internal void Leave(string own, Guid boleto)
    {
        lock (door)
        {
            gone[boleto] = clock.GetUtcNow();
            if (sheets.TryGetValue(own, out var sheet) && sheet.Known?.CorrelationId == boleto) sheets.Remove(own);
        }
    }

    /// <summary>
    /// Goes over the boletos this account issued for the order and that are neither the charge it holds nor the one that
    /// paid it, each with what is known of it: null when nobody knows whether it was issued. False when one of them stays, or
    /// is on its way to the order at this moment; of an order already paid, only one still being asked for is waited for.
    /// </summary>
    internal async Task<bool> ClearAsync(SiteOrder order, string account, string? paidBy, Func<string, PicPayBoleto?, Task<PicPayBoletoLeave>> leave)
    {
        List<(string Own, PicPayBoletoSheet Sheet)> loose;
        lock (door)
        {
            Forget();
            var now = clock.GetUtcNow();
            var kept = new[] { order.Charge?.Id, paidBy };
            var mine = sheets.Where(item => PicPayChargeId.OrderOf(item.Key) == order.Id && item.Value.Account == account &&
                !(item.Value.Known is { } boleto && kept.Contains(PicPayChargeId.OfBoleto(item.Key, boleto.CorrelationId)))).ToList();
            if (mine.Exists(item => !item.Value.IsFree || (paidBy is null && item.Value.IsArriving(now, options.Value.BoletoKeeping)))) return false;
            loose = [.. mine.Select(item => (item.Key, item.Value))];
            foreach (var (_, sheet) in loose) sheet.IsLeaving = true;
        }

        var isClear = true;
        try
        {
            foreach (var (own, sheet) in loose)
            {
                var left = await leave(own, sheet.Known);
                lock (door)
                {
                    if (left.Boleto is { } boleto) gone[boleto] = clock.GetUtcNow();
                    if (left.IsGone) Remove(own, sheet);
                }

                isClear &= left.MayCharge;
            }
        }
        finally
        {
            lock (door)
            {
                foreach (var (_, sheet) in loose) sheet.IsLeaving = false;
            }
        }

        return isClear;
    }

    private void Remove(string own, PicPayBoletoSheet sheet)
    {
        if (sheets.TryGetValue(own, out var there) && there == sheet) sheets.Remove(own);
    }

    private void Forget()
    {
        var since = clock.GetUtcNow() - options.Value.BoletoRemembered;
        foreach (var (own, _) in sheets.Where(item => item.Value.IsFree && item.Value.Since < since).ToList()) sheets.Remove(own);
        foreach (var (boleto, _) in gone.Where(item => item.Value < since).ToList()) gone.Remove(boleto);
    }
}
