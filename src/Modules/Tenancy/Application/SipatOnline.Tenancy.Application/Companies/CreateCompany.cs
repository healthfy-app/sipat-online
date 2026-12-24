using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Provisioning;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// A new company as it was sold: the plan and the limit are checked first, then the company is created with its
/// administrator, put on its plan (the smallest when none was given) and given its limit and its last open day when it has them.
/// All in one transaction: a step that fails leaves no company half made (in Bronze, with no limit, its key taken).
/// </summary>
public sealed class CreateCompany(
    IUseCase<ProvisionCompanyCommand, TenantSummary> provisionCompany,
    IUseCase<ChangeCompanyPlanCommand, CompanyPlan> changePlan,
    IUseCase<ChangeCompanyPeopleLimitCommand, Done> changePeopleLimit,
    IUseCase<ChangeCompanyAccessCommand, CompanySettings> changeAccess,
    IApplicationUnitOfWork unitOfWork) : IUseCase<CreateTenantRequest, TenantSummary>
{
    public async Task<Result<TenantSummary>> HandleAsync(CreateTenantRequest request, CancellationToken cancellationToken)
    {
        if (request.Plan is not null && !PlanCatalog.TryParse(request.Plan, out _)) return Result<TenantSummary>.Failure(PlanErrors.Invalid);
        if (!CompanyPeopleLimit.IsValid(request.MaxPeople)) return Result<TenantSummary>.Failure(TenancyErrors.PeopleLimitInvalid);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var provisioned = await provisionCompany.HandleAsync(
            new ProvisionCompanyCommand(request.Key, request.Name, request.AdminLoginIdentifier, request.AdminDisplayName, request.AdminPassword),
            cancellationToken);
        if (!provisioned.IsSuccess) return provisioned;

        var company = provisioned.Value.Id;
        var plan = await changePlan.HandleAsync(new ChangeCompanyPlanCommand(company, request.Plan ?? nameof(CompanyPlan.Bronze)), cancellationToken);
        if (!plan.IsSuccess) return Result<TenantSummary>.Failure(plan.Error);
        if (request.MaxPeople is { } maxPeople &&
            await changePeopleLimit.HandleAsync(new ChangeCompanyPeopleLimitCommand(company, maxPeople), cancellationToken) is { IsSuccess: false } limit)
            return Result<TenantSummary>.Failure(limit.Error);
        if (request.AccessUntil is { } accessUntil &&
            await changeAccess.HandleAsync(new ChangeCompanyAccessCommand(company, accessUntil, null), cancellationToken) is { IsSuccess: false } access)
            return Result<TenantSummary>.Failure(access.Error);

        await transaction.CommitAsync(cancellationToken);
        return provisioned;
    }
}
