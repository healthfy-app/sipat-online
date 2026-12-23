using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Visits;

/// <summary>
/// Whether a company opens to someone who is not of it: any active one to the operation, and to the manager of a partner only
/// the active ones of that partner. Who goes in is written down (<see cref="CompanyVisitJournal"/>). Asked at every request
/// made from inside it, so a company turned off, or taken from the partner, closes at once.
/// </summary>
public sealed class VisitCompany(ITenantStore tenants, IPartnerDirectory partners, CompanyVisitJournal journal) : IUseCase<VisitCompanyCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(VisitCompanyCommand command, CancellationToken cancellationToken)
    {
        var open = command.Partner is { } partner
            ? await partners.TakesCareOfAsync(partner, command.Company, cancellationToken)
            : await tenants.FindAsync(command.Company, cancellationToken) is { IsActive: true, Kind: TenantKind.Company };
        if (!open) return VisitErrors.CompanyNotFound;

        await journal.WriteAsync(command, cancellationToken);
        return Done.Success;
    }
}
