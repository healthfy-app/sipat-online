using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// The operation puts a company under a partner, moves it to another, or takes it away. The partner's managers lose it at
/// their next request: the link is read on every one.
/// </summary>
public sealed class LinkCompanyToPartner(
    PartnerDesk desk,
    ITenantStore tenants) : IUseCase<LinkCompanyToPartnerCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(LinkCompanyToPartnerCommand command, CancellationToken cancellationToken)
    {
        if (!desk.IsOperation) return Result<bool>.Failure(PartnerErrors.Forbidden);
        if (await tenants.FindAsync(new TenantId(command.CompanyId), cancellationToken) is not { Kind: TenantKind.Company } company)
            return Result<bool>.Failure(PartnerErrors.CompanyNotFound);

        string action;
        if (command.PartnerId is { } partnerId)
        {
            if (await tenants.FindAsync(new TenantId(partnerId), cancellationToken) is not { } partner)
                return Result<bool>.Failure(PartnerErrors.PartnerNotFound);
            var linked = company.LinkToPartner(partner);
            if (!linked.IsSuccess) return Result<bool>.Failure(linked.Error);
            action = "tenant.partner_linked";
        }
        else
        {
            if (!company.UnlinkFromPartner()) return Result<bool>.Success(false);
            action = "tenant.partner_unlinked";
        }

        // the audit first: the store's save takes it along
        await desk.WriteAsync(company.Id, action, "tenant", command.PartnerId ?? Guid.Empty, cancellationToken);
        // a demonstration put under a partner that already has one: refused by the database, answered as a conflict
        return await tenants.TrySaveAsync(company, cancellationToken);
    }
}
