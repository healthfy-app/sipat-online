using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operator sets how many people the company may have, or takes the limit away. Lowering it under what the company has
/// takes nobody's access away; it only lets nobody else in.
/// </summary>
public sealed class ChangeCompanyPeopleLimit(ICurrentActor actor, ITenantContext tenantContext, ICompanySettingsStore companies, IAuditTrail audit,
    TimeProvider clock) : IUseCase<ChangeCompanyPeopleLimitCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ChangeCompanyPeopleLimitCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<bool>.Failure(TenancyErrors.PeopleLimitForbidden);
        if (!CompanyPeopleLimit.IsValid(command.MaxPeople)) return Result<bool>.Failure(TenancyErrors.PeopleLimitInvalid);
        if (await companies.FindAsync(command.CompanyId, cancellationToken) is not { } company)
            return Result<bool>.Failure(TenancyErrors.PeopleLimitNotFound);

        if (company.MaxPeople != command.MaxPeople)
        {
            await audit.WriteCompanyChangeAsync(actor, company.Id, "tenant.people_limit.changed", clock, cancellationToken);
            await companies.SaveAsync(company with { MaxPeople = command.MaxPeople }, cancellationToken);
        }

        return Result<bool>.Success(true);
    }
}
