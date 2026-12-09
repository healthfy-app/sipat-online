using FluentValidation;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Branding;

/// <summary>The company's administrator, or the operator inside it, changes its logo address, colors and domain.</summary>
public sealed class UpdateCompanyBranding(
    ITenantContext tenantContext,
    ICurrentActor actor,
    ITenantStore tenants,
    IAuditTrail audit,
    IValidator<UpdateTenantBrandingRequest> validator,
    TimeProvider clock) : IUseCase<UpdateTenantBrandingRequest, TenantBrandingResponse>
{
    public async Task<Result<TenantBrandingResponse>> HandleAsync(UpdateTenantBrandingRequest request, CancellationToken cancellationToken)
    {
        if (!actor.IsInRole(PlatformRoles.ClientAdmin) && !actor.IsInRole(PlatformRoles.PlatformOperator))
            return Result<TenantBrandingResponse>.Failure(TenancyErrors.BrandingForbidden);

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var failure = validation.Errors[0];
            return Result<TenantBrandingResponse>.Failure(TenancyErrors.Invalid(failure.ErrorCode, failure.ErrorMessage));
        }

        if (tenantContext.CurrentTenantId is not { IsEmpty: false } companyId)
            return Result<TenantBrandingResponse>.Failure(TenancyErrors.CompanyContextRequired);
        var tenant = await tenants.FindAsync(companyId, cancellationToken);
        if (tenant is null) return Result<TenantBrandingResponse>.Failure(TenancyErrors.BrandingNotFound);

        var updated = tenant.UpdateBranding(request.LogoReference, request.PrimaryColor, request.SecondaryColor, request.CustomDomain);
        if (!updated.IsSuccess) return Result<TenantBrandingResponse>.Failure(updated.Error);
        if (string.IsNullOrWhiteSpace(actor.UserId)) return Result<TenantBrandingResponse>.Failure(TenancyErrors.BrandingActorRequired);

        // the audit first: the store's save takes it along with the change
        await audit.WriteAsync(new AuditRecord(actor.UserId, companyId, "tenant.branding.updated",
            "tenant", tenant.Id.Value.ToString("D"), clock.GetUtcNow()), cancellationToken);
        await tenants.SaveAsync(tenant, cancellationToken);
        return Result<TenantBrandingResponse>.Success(new TenantBrandingResponse(tenant.Key.Value, tenant.Name.Value,
            tenant.Branding.LogoReference, tenant.Branding.PrimaryColor.Value, tenant.Branding.SecondaryColor.Value, tenant.Branding.CustomDomain));
    }
}
