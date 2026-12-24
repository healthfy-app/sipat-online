using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Contracts;
using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Tenancy.Infrastructure.Adapters;

/// <summary>The managers of a partner, whose accounts the Identity module makes.</summary>
public sealed class IdentityPartnerManagers(ICompanyAccounts accounts, IAccountPasswords passwords) : IPartnerManagerProvisioner
{
    public Task<bool> AcceptsAsync(string? password) => passwords.AcceptsAsync(password);

    public Task<Result<Guid>> ProvisionAsync(
        TenantId partnerId, string? loginIdentifier, string? displayName, string? password, CancellationToken cancellationToken) =>
        accounts.OpenPartnerManagerAsync(partnerId.Value, loginIdentifier, displayName, password, cancellationToken);
}
