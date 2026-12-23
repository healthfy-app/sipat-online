using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// The operation puts a company under a partner, moves it to another, or takes it away. The partner's managers lose it at
/// their next request: the link is read on every one.
/// </summary>
public sealed class LinkCompanyToPartner(PartnerDesk desk, ITenantStore tenants, AuditedChange audited, AuditLines lines)
    : IUseCase<LinkCompanyToPartnerCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(LinkCompanyToPartnerCommand command, CancellationToken cancellationToken)
    {
        if (!desk.IsOperation) return PartnerErrors.Forbidden;
        if (await tenants.FindAsync(new TenantId(command.CompanyId), cancellationToken) is not { Kind: TenantKind.Company } company)
            return PartnerErrors.CompanyNotFound;

        string action;
        if (command.PartnerId is { } partnerId)
        {
            if (await tenants.FindAsync(new TenantId(partnerId), cancellationToken) is not { } partner)
                return PartnerErrors.PartnerNotFound;
            var linked = company.LinkToPartner(partner);
            if (!linked.IsSuccess) return linked.Error;
            action = "tenant.partner_linked";
        }
        else
        {
            if (!company.UnlinkFromPartner()) return Done.Success;
            action = "tenant.partner_unlinked";
        }

        // a demonstration put under a partner that already has one: refused by the database, answered as a conflict
        return await audited.RunAsync(token => tenants.SavePartnerAsync(company, token),
            _ => lines.In(company.Id, action, "tenant", command.PartnerId ?? Guid.Empty), cancellationToken);
    }
}
