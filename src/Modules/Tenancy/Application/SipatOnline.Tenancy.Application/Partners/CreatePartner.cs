using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// The operation opens a partner with its first manager. The partner's key shares the addresses with the companies', so a
/// key in use by either is refused. Both exist, with their record, or neither does.
/// </summary>
public sealed class CreatePartner(
    PartnerDesk desk,
    ITenantStore tenants,
    IPartnerManagerProvisioner managers,
    IApplicationUnitOfWork unitOfWork,
    IPortalAddresses addresses,
    TimeProvider clock) : IUseCase<CreatePartnerCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(CreatePartnerCommand command, CancellationToken cancellationToken)
    {
        if (!desk.IsOperation) return Result<Guid>.Failure(PartnerErrors.Forbidden);
        var created = Tenant.CreatePartner(command.Key, command.Name, command.Cnpj, clock.GetUtcNow());
        if (!created.IsSuccess) return Result<Guid>.Failure(created.Error);
        var partner = created.Value;
        if (addresses.IsOperation(partner.Key.Value)) return Result<Guid>.Failure(TenancyErrors.KeyDuplicate);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var added = await tenants.AddAsync(partner, cancellationToken);
        if (!added.IsSuccess) return Result<Guid>.Failure(added.Error);
        var manager = await managers.ProvisionAsync(partner.Id, command.ManagerLogin, command.ManagerName, command.ManagerPassword,
            cancellationToken);
        if (!manager.IsSuccess) return Result<Guid>.Failure(manager.Error);

        await desk.WriteAsync(partner.Id, "partner.created", "tenant", partner.Id.Value, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<Guid>.Success(partner.Id.Value);
    }
}
