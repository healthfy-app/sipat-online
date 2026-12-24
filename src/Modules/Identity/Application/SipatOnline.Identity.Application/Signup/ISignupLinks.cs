using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Links;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>The links of the companies and the doors of their login pages, as the public side of the signup reads them.</summary>
public interface ISignupLinks
{
    /// <summary>Whether the company has a way to sign up now; kept for a short while, as every visit to the login page asks it.</summary>
    Task<SignupAvailability> AvailabilityAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>The link of the company with this key, never the door; the key of one company opens nothing at another's address.</summary>
    Task<SignupLinkRecord?> ByKeyAsync(TenantId tenant, string keyHash, CancellationToken cancellationToken);

    /// <summary>The link, while it still has this key.</summary>
    Task<SignupLinkRecord?> ByIdAsync(Guid linkId, string keyHash, CancellationToken cancellationToken);

    /// <summary>The door of the company's login page; one that nobody used or changed yet is open, and has no id.</summary>
    Task<SignupLinkRecord> DoorAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Puts the door of the company in the table, when it is not there yet, so it has a row to be held.</summary>
    Task KeepDoorAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>One more who gave a name and a registration that are not together on the HR list.</summary>
    Task CountMissAsync(Guid linkId, CancellationToken cancellationToken);
}
