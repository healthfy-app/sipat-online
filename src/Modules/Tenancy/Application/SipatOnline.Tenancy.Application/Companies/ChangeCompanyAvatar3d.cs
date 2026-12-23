using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operator turns the 3D character off or back on for a company. On, as every company starts, each person's avatar is
/// alive where the device draws it; off, it is its picture. What each person chose stays as it is.
/// </summary>
public sealed class ChangeCompanyAvatar3d(CompanyDesk desk) : IUseCase<ChangeCompanyAvatar3dCommand, Done>
{
    // the company keeps whether it is off: on, as every company starts, is not off
    public async Task<Result<Done>> HandleAsync(ChangeCompanyAvatar3dCommand command, CancellationToken cancellationToken) =>
        (await desk.ChangeAsync(command.CompanyId, new CompanyChange(TenancyErrors.Avatar3dForbidden, TenancyErrors.Avatar3dNotFound,
            company => company with { Avatar3dDisabled = !command.Enabled },
            command.Enabled ? CompanyAuditActions.Avatar3dEnabled : CompanyAuditActions.Avatar3dDisabled), cancellationToken)).AsDone();
}
