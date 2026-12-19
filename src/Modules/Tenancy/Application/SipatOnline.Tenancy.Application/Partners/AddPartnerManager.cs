using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>The operation gives a partner one more manager.</summary>
public sealed class AddPartnerManager(
    PartnerDesk desk,
    ITenantStore tenants,
    IPartnerManagerProvisioner managers,
    IApplicationUnitOfWork unitOfWork) : IUseCase<AddPartnerManagerCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(AddPartnerManagerCommand command, CancellationToken cancellationToken)
    {
        if (!desk.IsOperation) return Result<Guid>.Failure(PartnerErrors.Forbidden);
        if (await tenants.FindAsync(new TenantId(command.PartnerId), cancellationToken) is not { Kind: TenantKind.Partner } partner)
            return Result<Guid>.Failure(PartnerErrors.PartnerNotFound);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var manager = await managers.ProvisionAsync(partner.Id, command.Login, command.Name, command.Password, cancellationToken);
        if (!manager.IsSuccess) return Result<Guid>.Failure(manager.Error);
        await desk.WriteAsync(partner.Id, "partner.manager_added", "user", manager.Value, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return manager;
    }
}
