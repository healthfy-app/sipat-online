using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>The operator puts a company on a plan of the site. The plan decides how much the company can personalize.</summary>
public sealed class ChangeCompanyPlan(ICurrentActor actor, ITenantContext tenantContext, ICompanySettingsStore companies, IAuditTrail audit, TimeProvider clock)
    : IUseCase<ChangeCompanyPlanCommand, CompanyPlan>
{
    public async Task<Result<CompanyPlan>> HandleAsync(ChangeCompanyPlanCommand command, CancellationToken cancellationToken)
    {
        // the name is read before anything else, as the route always did
        if (!PlanCatalog.TryParse(command.Plan, out var plan)) return Result<CompanyPlan>.Failure(TenancyErrors.PlanInvalid);
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<CompanyPlan>.Failure(TenancyErrors.PlanForbidden);
        if (await companies.FindAsync(command.CompanyId, cancellationToken) is not { } company)
            return Result<CompanyPlan>.Failure(TenancyErrors.PlanNotFound);

        // recorded even when it stays the same: a new company's first plan is recorded this way
        await audit.WriteCompanyChangeAsync(actor, company.Id, "tenant.plan.changed", clock, cancellationToken);
        await companies.SaveAsync(company with { Plan = plan }, cancellationToken);
        return Result<CompanyPlan>.Success(plan);
    }
}
