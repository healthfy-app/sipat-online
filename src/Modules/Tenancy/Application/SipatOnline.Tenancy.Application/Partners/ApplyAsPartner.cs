using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Domain.Contacts;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// Someone asks on the site to be a partner (a reseller). It pays nothing: the partner is made whole, with its address and
/// its first manager, and left turned off and marked as waiting. Its address answers nobody until SIPAT Online approves it
/// (DecidePartnerApplication), and SIPAT Online is told by e-mail in the same transaction.
/// </summary>
public sealed class ApplyAsPartner(
    NewAddress address,
    IPartnerManagerProvisioner managers,
    ISiteMailOutbox mails,
    AuditedChange audited,
    PartnerApplicationDoor door,
    TimeProvider clock) : IUseCase<ApplyAsPartnerCommand, Guid>
{
    /// <summary>What the site asks of this password, over what the platform asks of any: its account takes care of other companies.</summary>
    public const int PasswordLength = 8;

    /// <summary>Who the partner's history says asked: nobody of the operation did.</summary>
    private const string Actor = AuditActors.Site;

    public async Task<Result<Guid>> HandleAsync(ApplyAsPartnerCommand command, CancellationToken cancellationToken)
    {
        if (ContactRules.Email(command.Email) is not { } email || ContactRules.Name(command.ManagerName) is not { } manager ||
            manager.Any(char.IsControl) || ContactRules.Phone(command.Phone) is not { } phone ||
            command.Password is not { Length: >= PasswordLength } password || !await managers.AcceptsAsync(password))
        {
            return Result<Guid>.Failure(PartnerErrors.ApplicationInvalid);
        }

        var created = Tenant.CreatePartner(command.Key, command.Name, command.Cnpj, clock.GetUtcNow());
        if (!created.IsSuccess) return Result<Guid>.Failure(created.Error);
        var partner = created.Value;
        // the same application sent twice is one: nothing is made again and SIPAT Online is not told twice
        if (await door.SentBeforeAsync(partner, email, cancellationToken) is { } sent) return Result<Guid>.Success(sent);
        // a ceiling for the whole site, beyond the route's per-address limit; only an application kept counts, so a mistake in
        // the form, a key in use or a login taken gives its place back
        if (!door.TryTake()) return Result<Guid>.Failure(PartnerErrors.ApplicationsCrowded);

        Result<Guid>? applied = null;
        try
        {
            applied = await audited.RunAsync(
                async token =>
                {
                    var opened = await address.OpenAsync(partner, born => born with { IsActive = false, AwaitingApproval = true, Contact = phone }, token);
                    if (!opened.IsSuccess) return Result<Guid>.Failure(opened.Error);
                    var account = await managers.ProvisionAsync(partner.Id, email, manager, password, token);
                    if (!account.IsSuccess) return Result<Guid>.Failure(account.Error);
                    await mails.AddAsync(SiteMailKind.PartnerApplied, partner.Id.Value, TimeSpan.Zero, token);
                    return Result<Guid>.Success(partner.Id.Value);
                },
                _ => new AuditRecord(Actor, partner.Id, PartnerAuditActions.Applied, CompanyAuditActions.Subject, partner.Id.Value.ToString("D"), clock.GetUtcNow()),
                cancellationToken);
            return applied;
        }
        finally
        {
            if (applied is not { IsSuccess: true }) door.GiveBack();
        }
    }
}
