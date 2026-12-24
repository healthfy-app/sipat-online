using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operation turns the prize draw at the end of each training on or off for a company. It starts off: no company has
/// to have one. Off, the draws already made stay kept, and nobody of the company sees them.
/// </summary>
public sealed class ChangeCompanyDraw(CompanyDesk desk) : IUseCase<ChangeCompanyDrawCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ChangeCompanyDrawCommand command, CancellationToken cancellationToken) =>
        (await desk.ChangeAsync(command.CompanyId, new CompanyChange(TenancyErrors.DrawForbidden, TenancyErrors.DrawNotFound,
            company => company with { DrawEnabled = command.Enabled },
            command.Enabled ? CompanyAuditActions.DrawEnabled : CompanyAuditActions.DrawDisabled), cancellationToken)).AsDone();
}
