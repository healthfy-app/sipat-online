using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>The operator puts a company on a plan of the site. The plan decides how much the company can personalize.</summary>
public sealed class ChangeCompanyPlan(CompanyDesk desk) : IUseCase<ChangeCompanyPlanCommand, CompanyPlan>
{
    public async Task<Result<CompanyPlan>> HandleAsync(ChangeCompanyPlanCommand command, CancellationToken cancellationToken)
    {
        // the name is read before anything else, as the route always did
        if (!PlanCatalog.TryParse(command.Plan, out var plan)) return TenancyErrors.PlanInvalid;
        var changed = await desk.ChangeAsync(command.CompanyId, new CompanyChange(TenancyErrors.PlanForbidden, TenancyErrors.PlanNotFound,
            company => company with { Plan = plan }, CompanyAuditActions.PlanChanged)
        {
            // a new company's first plan is recorded this way, even when it is the one every company is born with
            IsAlwaysRecorded = true,
        }, cancellationToken);
        return changed.Map(_ => plan);
    }
}
