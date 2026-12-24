using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>What an application meets before anything is made of it: the very same one, sent before and still waiting, and the ceiling of the site.</summary>
public sealed class PartnerApplicationDoor(ITenantStore tenants, IPartnerQueries partners, IPartnerApplicationCeiling ceiling)
{
    /// <summary>
    /// The application already kept for this address, this CNPJ and this e-mail while nobody has decided it: the page sent it
    /// and lost the answer (a weak network, a second tap), and hearing "address in use" would send the person away from a
    /// request that did arrive. What does not match in all of them is another person's, and says nothing of it.
    /// </summary>
    public async Task<Guid?> SentBeforeAsync(Tenant partner, string email, CancellationToken cancellationToken)
    {
        if (await tenants.FindByKeyAsync(partner.Key, cancellationToken) is not { Kind: TenantKind.Partner } kept || kept.Cnpj != partner.Cnpj) return null;
        return await partners.FindAsync(kept.Id.Value, cancellationToken) is { AwaitingApproval: true } applicant &&
            string.Equals(applicant.ManagerEmail, email, StringComparison.OrdinalIgnoreCase)
            ? kept.Id.Value
            : null;
    }

    /// <inheritdoc cref="IPartnerApplicationCeiling.TryTake"/>
    public bool TryTake() => ceiling.TryTake();

    /// <inheritdoc cref="IPartnerApplicationCeiling.GiveBack"/>
    public void GiveBack() => ceiling.GiveBack();
}
