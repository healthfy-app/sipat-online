using Microsoft.Extensions.Options;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The token of the account in use, shared by every request until shortly before it ends; one sign-in at a time. Each product
/// of PicPay signs in by itself and keeps its own (<see cref="PicPayBoletoTokens"/>).
/// </summary>
public class PicPayTokens(IOptions<PicPayOptions> options, TimeProvider clock) : IDisposable
{
    private readonly SemaphoreSlim door = new(1, 1);
    private volatile KeptToken? kept;

    internal async Task<string> OfAsync(object account, Func<Task<PicPayToken>> signIn, CancellationToken cancellationToken)
    {
        await door.WaitAsync(cancellationToken);
        try
        {
            if (kept is { } now && now.Account.Equals(account) && now.Until > clock.GetUtcNow()) return now.Value;
            var token = await signIn();
            Keep(account, token);
            return token.AccessToken!;
        }
        finally
        {
            door.Release();
        }
    }

    /// <summary>The token of a sign-in just made, in the place of the one that was there.</summary>
    internal void Keep(object account, PicPayToken token) =>
        kept = new KeptToken(account, token.AccessToken!, clock.GetUtcNow().AddSeconds(token.ExpiresIn) - options.Value.TokenMargin);

    /// <summary>After this token was refused, the next call signs in again; one that already took its place stays.</summary>
    internal void Forget(string token)
    {
        if (kept?.Value == token) kept = null;
    }

    public void Dispose()
    {
        door.Dispose();
        GC.SuppressFinalize(this);
    }

    private sealed record KeptToken(object Account, string Value, DateTimeOffset Until);
}
