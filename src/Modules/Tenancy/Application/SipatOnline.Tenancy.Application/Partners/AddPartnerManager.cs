using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>The operation gives a partner one more manager.</summary>
public sealed class AddPartnerManager(OperationDesk operation, ITenantStore tenants, IPartnerManagerProvisioner managers)
    : IUseCase<AddPartnerManagerCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(AddPartnerManagerCommand command, CancellationToken cancellationToken)
    {
        if (!operation.IsAsking) return PartnerErrors.Forbidden;
        if (await tenants.FindAsync(new TenantId(command.PartnerId), cancellationToken) is not { Kind: TenantKind.Partner } partner)
            return PartnerErrors.PartnerNotFound;

        return await operation.KeepAsync(
            token => managers.ProvisionAsync(partner.Id, command.Login, command.Name, command.Password, token),
            (lines, manager) => lines.In(partner.Id, PartnerAuditActions.ManagerAdded, PartnerAuditActions.ManagerSubject, manager), cancellationToken);
    }
}
