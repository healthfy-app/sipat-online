using Microsoft.Extensions.Options;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// Sees that each boleto is issued once by this server: PicPay takes two with the same id of the site's, so of two clicks
/// that come together the second waits for the boleto of the first. One that failed is forgotten, and may be asked again.
/// </summary>
public sealed class PicPayBoletoPress(IOptions<PicPayOptions> options, TimeProvider clock)
{
    private readonly Lock door = new();
    private readonly Dictionary<string, (Lazy<Task<PicPayBoleto>> Boleto, DateTimeOffset Since)> issued = new(StringComparer.Ordinal);

    internal async Task<PicPayBoleto> OnceAsync(string own, Func<Task<PicPayBoleto>> issue)
    {
        Lazy<Task<PicPayBoleto>> boleto;
        lock (door)
        {
            var now = clock.GetUtcNow();
            foreach (var old in issued.Where(item => now - item.Value.Since > options.Value.BoletoRemembered).Select(item => item.Key).ToList()) issued.Remove(old);
            if (issued.TryGetValue(own, out var there)) boleto = there.Boleto;
            else issued[own] = (boleto = new Lazy<Task<PicPayBoleto>>(issue), now);
        }

        try
        {
            return await boleto.Value;
        }
        catch
        {
            lock (door)
            {
                if (issued.TryGetValue(own, out var there) && there.Boleto == boleto) issued.Remove(own);
            }

            throw;
        }
    }
}
