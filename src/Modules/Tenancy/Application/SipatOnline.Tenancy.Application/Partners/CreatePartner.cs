using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// The operation opens a partner with its first manager. The partner's key shares the addresses with the companies', so a
/// key in use by either is refused. Both exist, with their record, or neither does.
/// </summary>
public sealed class CreatePartner(OperationDesk operation, NewAddress addresses, IPartnerManagerProvisioner managers, TimeProvider clock)
    : IUseCase<CreatePartnerCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(CreatePartnerCommand command, CancellationToken cancellationToken)
    {
        if (!operation.IsAsking) return PartnerErrors.Forbidden;
        var created = Tenant.CreatePartner(command.Key, command.Name, command.Cnpj, clock.GetUtcNow());
        if (!created.IsSuccess) return created.Error;
        var partner = created.Value;

        return await operation.KeepAsync(
            async token =>
            {
                var opened = await addresses.OpenAsync(partner, token);
                if (!opened.IsSuccess) return opened.Error;
                var manager = await managers.ProvisionAsync(partner.Id, command.ManagerLogin, command.ManagerName, command.ManagerPassword, token);
                return manager.Map(_ => partner.Id.Value);
            },
            (lines, id) => lines.In(partner.Id, PartnerAuditActions.Created, CompanyAuditActions.Subject, id), cancellationToken);
    }
}
