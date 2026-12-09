using FluentValidation;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

public sealed class PlatformUserManagementService(
    ICurrentActor currentActor,
    ITenantContext tenantContext,
    IPlatformUserManagementStore platformUserStore,
    IUserAccountStore accountStore,
    IApplicationUnitOfWork unitOfWork,
    IAuditTrail auditTrail,
    IValidator<ProvisionUserRequest> provisionUserValidator,
    TimeProvider timeProvider)
{
    public async Task<Result<PlatformUserSummary>> ProvisionAsync(
        Guid tenantGuid,
        ProvisionUserRequest request,
        CancellationToken cancellationToken)
    {
        if (!currentActor.IsInRole(PlatformRoles.PlatformOperator) ||
            tenantContext.CurrentTenantId is not null)
        {
            return Result<PlatformUserSummary>.Failure(PlatformUserErrors.Forbidden);
        }

        var validation = await provisionUserValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var failure = validation.Errors[0];
            return Result<PlatformUserSummary>.Failure(PlatformUserErrors.Refused(failure.ErrorCode, failure.ErrorMessage));
        }

        if (!Guid.TryParse(currentActor.UserId, out var actorId))
        {
            return Result<PlatformUserSummary>.Failure(PlatformUserErrors.ActorRequired);
        }

        var tenantId = new TenantId(tenantGuid);
        if (tenantId.IsEmpty)
        {
            return Result<PlatformUserSummary>.Failure(PlatformUserErrors.CompanyNotFound);
        }

        var tenant = await platformUserStore.FindAsync(tenantGuid, cancellationToken);
        if (tenant is null)
        {
            return Result<PlatformUserSummary>.Failure(PlatformUserErrors.CompanyNotFound);
        }

        if (!tenant.IsActive)
        {
            return Result<PlatformUserSummary>.Failure(PlatformUserErrors.CompanyInactive);
        }

        var userResult = User.Create(
            tenantId,
            request.LoginIdentifier,
            request.DisplayName,
            timeProvider.GetUtcNow());
        if (!userResult.IsSuccess)
        {
            return Result<PlatformUserSummary>.Failure(userResult.Error);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var createResult = await accountStore.CreateAsync(
            userResult.Value,
            request.InitialPassword,
            request.Role,
            cancellationToken);
        if (!createResult.IsSuccess)
        {
            return Result<PlatformUserSummary>.Failure(createResult.Error);
        }

        await auditTrail.WriteAsync(
            new AuditRecord(
                actorId.ToString("D"),
                tenantId,
                "identity.platform_user.provisioned",
                "user",
                createResult.Value.Id.Value.ToString("D"),
                timeProvider.GetUtcNow()),
            cancellationToken);
        if (request.Role == PlatformRoles.ClientAdmin)
        {
            await auditTrail.WriteAsync(
                new AuditRecord(
                    actorId.ToString("D"),
                    tenantId,
                    UserAuditActions.LevelGiven,
                    "user",
                    createResult.Value.Id.Value.ToString("D"),
                    timeProvider.GetUtcNow()),
                cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        var user = createResult.Value;
        return Result<PlatformUserSummary>.Success(
            new PlatformUserSummary(
                user.Id.Value,
                tenantId.Value,
                tenant.Key,
                tenant.Name,
                user.LoginIdentifier.Value,
                user.DisplayName.Value,
                [request.Role],
                user.IsActive,
                user.CreatedAt));
    }
}
