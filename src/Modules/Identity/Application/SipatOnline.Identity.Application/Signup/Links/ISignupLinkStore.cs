using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup.Links;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>The links of a company and the door of its login page. Each change finds what it changes by itself.</summary>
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

    /// <summary>Refused when another link took its key a moment before.</summary>
    Task<Result<Done>> AddAsync(SignupLinkRecord link, CancellationToken cancellationToken);

    /// <summary>
    /// Saves what the company may change of a link, or of the door. Refused when it is not there any more, or when another
    /// link took its new key a moment before.
    /// </summary>
    Task<Result<Done>> UpdateAsync(SignupLinkRecord link, CancellationToken cancellationToken);

    /// <summary>Takes a link away. Who signed up by it stays.</summary>
    Task RemoveAsync(TenantId tenant, Guid linkId, CancellationToken cancellationToken);
}
