using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>
/// An account made together with what it takes care of: the administrator of a company being opened, or a manager of a
/// partner. It runs in the transaction of who asks, so neither stays without the other, and the history of the company
/// starts with who was given it.
/// </summary>
public sealed class AccountOpening(AccountProvisioning accounts)
{
    public async Task<Result<Guid>> OpenAsync(
        TenantId tenantId, string? login, string? name, string? password, string role, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(password)) return IdentityErrors.OpeningIncomplete;
        var account = new ProvisionUserRequest(login ?? string.Empty, name ?? string.Empty, password, role);
        return (await accounts.ProvisionAsync(tenantId, account, made: null, cancellationToken)).Map(user => user.Id.Value);
    }
}
