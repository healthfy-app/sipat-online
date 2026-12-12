namespace SipatOnline.Identity.Application.Sessions;

/// <summary>
/// The brute-force guard of the login, per account: the address it was typed at and the login. A whole factory signs in
/// through one network address at the start of a shift, so the address alone is not what is counted.
/// </summary>
public interface ILoginThrottle
{
    /// <summary>False when this login, at this address, already used its tries of the current minute.</summary>
    Task<bool> TryAcquireAsync(string host, string? loginIdentifier, CancellationToken cancellationToken);
}
