using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operator says whether a company is a demonstration. Nothing changes for its people; the operation stops counting
/// it as a client.
/// </summary>
public sealed class ChangeCompanyDemo(CompanyDesk desk) : IUseCase<ChangeCompanyDemoCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ChangeCompanyDemoCommand command, CancellationToken cancellationToken) =>
        (await desk.ChangeAsync(command.CompanyId, new CompanyChange(TenancyErrors.DemoForbidden, TenancyErrors.DemoNotFound,
            company => company with { IsDemo = command.IsDemo },
            command.IsDemo ? CompanyAuditActions.DemoMarked : CompanyAuditActions.DemoUnmarked), cancellationToken)).AsDone();
}
