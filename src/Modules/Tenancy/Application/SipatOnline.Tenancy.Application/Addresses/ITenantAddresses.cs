namespace SipatOnline.Tenancy.Application.Addresses;

/// <summary>The companies and the partners by their address, asked at every request of theirs.</summary>
public interface ITenantAddresses
{
    /// <summary>
    /// The active company or partner that answers at <paramref name="subdomain"/> (the part before the platform's domain);
    /// null when nobody does, when it is not a name an address may have, or when who had it is turned off.
    /// </summary>
    Task<HostTenant?> OwnerOfAsync(string subdomain, CancellationToken cancellationToken);
}
