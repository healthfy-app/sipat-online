using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>Creates the account of a manager of a partner, signed in at the partner's address.</summary>
public interface IPartnerManagerProvisioner
{
    /// <summary>Whether the platform takes this password for an account, asked before anything is made.</summary>
    Task<bool> AcceptsAsync(string? password);

    Task<Result<Guid>> ProvisionAsync(TenantId partnerId, string? loginIdentifier, string? displayName, string? password,
        CancellationToken cancellationToken);
}
