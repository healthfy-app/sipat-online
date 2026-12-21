using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Application.Provisioning;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operator creates a company with its first administrator. Both exist, with their record, or neither does. The address
/// goes through the same door as a partner's: the operation's own is refused.
/// </summary>
public sealed class ProvisionCompany(
    ICurrentActor actor,
    NewAddress addresses,
    IInitialClientAdminProvisioner administrators,
    IApplicationUnitOfWork unitOfWork,
    IAuditTrail audit,
    TimeProvider clock) : IUseCase<ProvisionCompanyCommand, TenantSummary>
{
    public async Task<Result<TenantSummary>> HandleAsync(ProvisionCompanyCommand command, CancellationToken cancellationToken)
    {
        if (!actor.IsInRole(PlatformRoles.PlatformOperator)) return Result<TenantSummary>.Failure(TenancyErrors.ProvisionForbidden);
        var actorId = actor.UserId;
        if (string.IsNullOrWhiteSpace(actorId)) return Result<TenantSummary>.Failure(TenancyErrors.ActorRequired);

        var created = Tenant.Create(command.Key, command.Name, clock.GetUtcNow());
        if (!created.IsSuccess) return Result<TenantSummary>.Failure(created.Error);
        var tenant = created.Value;

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var added = await addresses.OpenAsync(tenant, cancellationToken);
        if (!added.IsSuccess) return Result<TenantSummary>.Failure(added.Error);

        var administrator = await administrators.ProvisionAsync(tenant.Id, command.AdminLoginIdentifier, command.AdminDisplayName, command.AdminPassword,
            cancellationToken);
        if (!administrator.IsSuccess) return Result<TenantSummary>.Failure(administrator.Error);

        await audit.WriteAsync(new AuditRecord(actorId, tenant.Id, "tenant.provisioned", "tenant", tenant.Id.Value.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<TenantSummary>.Success(TenantSummary.Of(tenant));
    }
}
