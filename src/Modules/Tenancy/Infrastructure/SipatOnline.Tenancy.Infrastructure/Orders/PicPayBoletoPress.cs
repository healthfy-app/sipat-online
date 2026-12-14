using Microsoft.Extensions.Options;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// Sees that each boleto is issued once by this server: PicPay takes two with the same id of the site's, so of two clicks
/// that come together the second waits for the boleto of the first. One that failed may be asked again, and whoever issues it
/// is told that it is not the first time: the answer may have been lost, and the boleto be there.
/// </summary>
public sealed class PicPayBoletoPress(IOptions<PicPayOptions> options, TimeProvider clock)
{
    private readonly Lock door = new();

    /// <summary>The boletos by the site's id; without one, it was asked for and nobody knows what came of it.</summary>
    private readonly Dictionary<string, (Lazy<Task<PicPayBoleto>>? Boleto, DateTimeOffset Since)> issued = new(StringComparer.Ordinal);

    internal async Task<PicPayBoleto> OnceAsync(string own, Func<bool, Task<PicPayBoleto>> issue)
    {
        Lazy<Task<PicPayBoleto>> boleto;
        lock (door)
        {
            var now = clock.GetUtcNow();
            foreach (var old in issued.Where(item => now - item.Value.Since > options.Value.BoletoRemembered).Select(item => item.Key).ToList()) issued.Remove(old);
            var isAgain = issued.TryGetValue(own, out var there);
            if (there.Boleto is { } known) boleto = known;
            else issued[own] = (boleto = new Lazy<Task<PicPayBoleto>>(() => issue(isAgain)), now);
        }

        try
        {
            return await boleto.Value;
        }
        catch
        {
            lock (door)
            {
                if (issued.TryGetValue(own, out var there) && there.Boleto == boleto) issued[own] = (null, there.Since);
            }

            throw;
        }
    }
}
