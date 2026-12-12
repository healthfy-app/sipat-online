using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The token of the account in use, shared by every request until shortly before it ends; one sign-in at a time.</summary>
public sealed class PicPayTokens(IOptions<PicPayOptions> options, TimeProvider clock) : IDisposable
{
    private readonly SemaphoreSlim door = new(1, 1);
    private volatile KeptToken? kept;

    internal async Task<string> OfAsync(PaymentAccount account, Func<Task<PicPayToken>> signIn, CancellationToken cancellationToken)
    {
        await door.WaitAsync(cancellationToken);
        try
        {
            if (kept is { } now && now.Account == account && now.Until > clock.GetUtcNow()) return now.Value;
            var token = await signIn();
            kept = new KeptToken(account, token.AccessToken!, clock.GetUtcNow().AddSeconds(token.ExpiresIn) - options.Value.TokenMargin);
            return token.AccessToken!;
        }
        finally
        {
            door.Release();
        }
    }

    /// <summary>After this token was refused, the next call signs in again; one that already took its place stays.</summary>
    internal void Forget(string token)
    {
        if (kept?.Value == token) kept = null;
    }

    public void Dispose() => door.Dispose();

    private sealed record KeptToken(PaymentAccount Account, string Value, DateTimeOffset Until);
}
