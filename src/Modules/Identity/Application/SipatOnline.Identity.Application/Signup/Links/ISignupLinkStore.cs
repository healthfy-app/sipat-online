using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>The links of a company and the door of its login page, read to be changed and saved. A link found here is kept until it is saved.</summary>
public interface ISignupLinkStore
{
    /// <summary>The links of the company, without the door of the login page.</summary>
    Task<int> CountLinksAsync(TenantId tenant, CancellationToken cancellationToken);

    /// <summary>A link of the company; never the door of the login page, which has no key, no end, and is never taken away.</summary>
    Task<SignupLinkRecord?> FindAsync(TenantId tenant, Guid linkId, CancellationToken cancellationToken);

    /// <summary>The door of the login page, in the table from now on.</summary>
    Task<SignupLinkRecord> KeptDoorAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Whether another link, of any company, has this key.</summary>
    Task<bool> KeyTakenAsync(string keyHash, Guid exceptLinkId, CancellationToken cancellationToken);

    /// <summary>Saves a new link, or what changed in one found, with whatever was written to the history.</summary>
    Task SaveAsync(SignupLinkRecord link, CancellationToken cancellationToken);

    /// <summary>The same, for a new key: false when another link took it a moment before, and then nothing is saved.</summary>
    Task<bool> SaveKeyAsync(SignupLinkRecord link, CancellationToken cancellationToken);

    /// <summary>Takes a link found away, with whatever was written to the history. Who signed up by it stays.</summary>
    Task RemoveAsync(SignupLinkRecord link, CancellationToken cancellationToken);
}
