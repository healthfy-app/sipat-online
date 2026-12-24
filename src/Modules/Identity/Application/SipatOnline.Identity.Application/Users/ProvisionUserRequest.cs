using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Users;

public sealed record ProvisionUserRequest(
    string LoginIdentifier,
    string DisplayName,
    string InitialPassword,
    string Role)
{
    /// <summary>What the request lacks, or null; the login and the name are for the account to judge.</summary>
    public DomainError? Refusal() =>
        Role is not (PlatformRoles.Participant or PlatformRoles.ClientAdmin) ? IdentityErrors.RoleInvalid
        : string.IsNullOrWhiteSpace(InitialPassword) ? IdentityErrors.InitialPasswordRequired
        : null;
}
