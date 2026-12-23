using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Contracts;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>The accounts another module asks for when it opens a company or a partner (<see cref="AccountOpening"/>).</summary>
public sealed class CompanyAccounts(AccountOpening opening) : ICompanyAccounts
{
    public Task<Result<Guid>> OpenAdministratorAsync(Guid companyId, string? login, string? name, string? password, CancellationToken cancellationToken) =>
        opening.OpenAsync(new TenantId(companyId), login, name, password, PlatformRoles.ClientAdmin, cancellationToken);

    public Task<Result<Guid>> OpenPartnerManagerAsync(Guid partnerId, string? login, string? name, string? password, CancellationToken cancellationToken) =>
        opening.OpenAsync(new TenantId(partnerId), login, name, password, PlatformRoles.PartnerManager, cancellationToken);
}
