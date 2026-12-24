namespace SipatOnline.Identity.Contracts;

/// <summary>Who is behind an account, for who writes to them.</summary>
public interface IAccountContacts
{
    /// <summary>Null when there is no such account.</summary>
    Task<AccountContact?> FindAsync(Guid accountId, CancellationToken cancellationToken);
}
