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
    OperationDesk operation,
    ITenantStore tenants,
    ICompanySettingsStore companies,
    ISiteMailOutbox mails) : IUseCase<DecidePartnerApplicationCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DecidePartnerApplicationCommand command, CancellationToken cancellationToken)
    {
        if (!operation.IsAsking) return PartnerErrors.Forbidden;
        if (await tenants.FindAsync(new TenantId(command.PartnerId), cancellationToken) is not { Kind: TenantKind.Partner } partner ||
            await companies.FindAsync(command.PartnerId, cancellationToken) is not { } settings)
        {
            return PartnerErrors.PartnerNotFound;
        }

        if (!settings.AwaitingApproval) return PartnerErrors.NotWaiting;

        return await operation.KeepAsync(
            async token =>
            {
                await companies.SaveAsync(settings with { IsActive = command.Approve, AwaitingApproval = false }, token);
                if (command.Approve) await mails.AddAsync(SiteMailKind.PartnerApproved, partner.Id.Value, TimeSpan.Zero, token);
            },
            lines => lines.In(partner.Id, command.Approve ? PartnerAuditActions.Approved : PartnerAuditActions.Refused, CompanyAuditActions.Subject, partner.Id.Value),
            cancellationToken);
    }
}
