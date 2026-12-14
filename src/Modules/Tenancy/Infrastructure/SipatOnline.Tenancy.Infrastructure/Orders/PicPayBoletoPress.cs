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
    internal async Task<PicPayBoleto> OnceAsync(string own, Func<bool, Task<PicPayBoleto>> issue, Func<PicPayBoleto, Task<PicPayBoleto>> read)
    {
        PicPayBoletoSheet sheet;
        Lazy<Task<PicPayBoleto>> asked;
        lock (door)
        {
            Forget();
            if (!sheets.TryGetValue(own, out var there)) sheets[own] = there = new PicPayBoletoSheet(clock.GetUtcNow());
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
                else if (boleto.Line is not null) sheet.IsGiven = true;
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

    /// <summary>
    /// Goes over the boletos of the order that never reached it, each with what is known of it: null when nobody knows
    /// whether it was issued. False when one of them stays, or is being asked for at this moment.
    /// </summary>
    internal async Task<bool> ClearAsync(Guid order, Func<string, PicPayBoleto?, Task<PicPayBoletoLeave>> leave)
    {
        List<(string Own, PicPayBoletoSheet Sheet)> loose;
        lock (door)
        {
            var mine = sheets.Where(item => PicPayChargeId.OrderOf(item.Key) == order && !item.Value.IsGiven).ToList();
            if (mine.Exists(item => item.Value.Readers > 0 || item.Value.IsLeaving)) return false;
            loose = [.. mine.Select(item => (item.Key, item.Value))];
            foreach (var (_, sheet) in loose) sheet.IsLeaving = true;
        }

        var isClear = true;
        foreach (var (own, sheet) in loose)
        {
            var left = PicPayBoletoLeave.Stays;
            try
            {
                left = await leave(own, sheet.Known);
            }
            finally
            {
                lock (door)
                {
                    sheet.IsLeaving = false;
                    if (left.Boleto is { } boleto) gone[boleto] = clock.GetUtcNow();
                    if (left.IsGone) Remove(own, sheet);
                }
            }

            isClear &= left.MayCharge;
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
