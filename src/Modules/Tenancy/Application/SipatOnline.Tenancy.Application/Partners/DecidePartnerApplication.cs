using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// SIPAT Online answers a partner that asked on the site. Approved, its address starts to answer and its manager is told by
/// e-mail; refused, it stays turned off and leaves the waiting list. Only a partner that waits is answered: the answer given
/// twice changes nothing.
/// </summary>
public sealed class DecidePartnerApplication(
    PartnerDesk desk,
    ITenantStore tenants,
    ICompanySettingsStore companies,
    ISiteMailOutbox mails,
    IApplicationUnitOfWork unitOfWork) : IUseCase<DecidePartnerApplicationCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DecidePartnerApplicationCommand command, CancellationToken cancellationToken)
    {
        if (!desk.IsOperation) return PartnerErrors.Forbidden;
        if (await tenants.FindAsync(new TenantId(command.PartnerId), cancellationToken) is not { Kind: TenantKind.Partner } partner ||
            await companies.FindAsync(command.PartnerId, cancellationToken) is not { } settings)
        {
            return PartnerErrors.PartnerNotFound;
        }

        if (!settings.AwaitingApproval) return PartnerErrors.NotWaiting;

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await desk.WriteAsync(partner.Id, command.Approve ? "partner.approved" : "partner.refused", "tenant", partner.Id.Value, cancellationToken);
        await companies.SaveAsync(settings with { IsActive = command.Approve, AwaitingApproval = false }, cancellationToken);
        if (command.Approve) await mails.AddAsync(SiteMailKind.PartnerApproved, partner.Id.Value, TimeSpan.Zero, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Done.Success;
    }
}
