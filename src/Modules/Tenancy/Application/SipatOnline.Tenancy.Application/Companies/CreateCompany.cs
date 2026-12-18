using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// A new company as it was sold: the plan and the limit are checked first, then the company is created with its
/// administrator, put on its plan (the smallest when none was given) and given its limit and its last open day when it has them.
/// </summary>
public sealed class CreateCompany(
    IUseCase<ProvisionCompanyCommand, TenantSummary> provisionCompany,
    IUseCase<ChangeCompanyPlanCommand, CompanyPlan> changePlan,
    IUseCase<ChangeCompanyPeopleLimitCommand, bool> changePeopleLimit,
    IUseCase<ChangeCompanyAccessCommand, CompanySettings> changeAccess) : IUseCase<CreateTenantRequest, TenantSummary>
{
    public async Task<Result<TenantSummary>> HandleAsync(CreateTenantRequest request, CancellationToken cancellationToken)
    {
        if (request.Plan is not null && !PlanCatalog.TryParse(request.Plan, out _)) return Result<TenantSummary>.Failure(TenancyErrors.PlanInvalid);
        if (!CompanyPeopleLimit.IsValid(request.MaxPeople)) return Result<TenantSummary>.Failure(TenancyErrors.PeopleLimitInvalid);

        var provisioned = await provisionCompany.HandleAsync(
            new ProvisionCompanyCommand(request.Key, request.Name, request.AdminLoginIdentifier, request.AdminDisplayName, request.AdminPassword),
            cancellationToken);
        if (!provisioned.IsSuccess) return provisioned;

        // The company exists by now, and its creator is the operator who may change both: as it always was, a refusal here
        // does not undo the company, nor turn its creation into an error.
        var company = provisioned.Value.Id;
        _ = await changePlan.HandleAsync(new ChangeCompanyPlanCommand(company, request.Plan ?? nameof(CompanyPlan.Bronze)), cancellationToken);
        if (request.MaxPeople is { } maxPeople)
            _ = await changePeopleLimit.HandleAsync(new ChangeCompanyPeopleLimitCommand(company, maxPeople), cancellationToken);
        if (request.AccessUntil is { } accessUntil)
            _ = await changeAccess.HandleAsync(new ChangeCompanyAccessCommand(company, accessUntil, null), cancellationToken);
        return provisioned;
    }
}
