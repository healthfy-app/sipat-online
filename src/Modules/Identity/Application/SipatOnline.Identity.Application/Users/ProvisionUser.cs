using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>
/// A new account in the company, made by whoever administrates the whole of it. Only the operation makes an
/// administrator, and a partner's manager, for its companies.
/// </summary>
public sealed class ProvisionUser(UserAccess access, AccountProvisioning accounts) : IUseCase<ProvisionUserRequest, User>
{
    public async Task<Result<User>> HandleAsync(ProvisionUserRequest request, CancellationToken cancellationToken)
    {
        var company = access.Company();
        if (!company.IsSuccess) return company.Error;
        var reach = await access.ReachAsync(cancellationToken);
        if (!reach.WholeCompany) return IdentityErrors.CannotProvision;
        if (request.Refusal() is { } lacking) return lacking;
        if (request.Role != PlatformRoles.Participant && reach.Level != CompanyLevel.Operation && !reach.ForPartner)
            return IdentityErrors.OnlyOperationAppoints;

        return await accounts.ProvisionAsync(company.Value, request, UserAuditActions.Provisioned, cancellationToken);
    }
}
