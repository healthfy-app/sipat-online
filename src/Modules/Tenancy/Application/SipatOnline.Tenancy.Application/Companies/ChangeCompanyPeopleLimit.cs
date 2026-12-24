using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operator sets how many people the company may have, or takes the limit away. Lowering it under what the company has
/// takes nobody's access away; it only lets nobody else in.
/// </summary>
public sealed class ChangeCompanyPeopleLimit(CompanyDesk desk) : IUseCase<ChangeCompanyPeopleLimitCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ChangeCompanyPeopleLimitCommand command, CancellationToken cancellationToken) =>
        (await desk.ChangeAsync(command.CompanyId, new CompanyChange(TenancyErrors.PeopleLimitForbidden, TenancyErrors.PeopleLimitNotFound,
            company => company with { MaxPeople = command.MaxPeople }, CompanyAuditActions.PeopleLimitChanged)
        {
            Invalid = CompanyPeopleLimit.IsValid(command.MaxPeople) ? null : TenancyErrors.PeopleLimitInvalid,
        }, cancellationToken)).AsDone();
}
