using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Quotes;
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
    IAuditTrail audit,
    IApplicationUnitOfWork unitOfWork,
    TimeProvider clock) : IUseCase<ApplyAsPartnerCommand, Guid>
{
    /// <summary>Who the partner's history says asked: nobody of the operation did.</summary>
    private const string Actor = "site";

    public async Task<Result<Guid>> HandleAsync(ApplyAsPartnerCommand command, CancellationToken cancellationToken)
    {
        var email = QuoteRequestRules.Optional(command.Email)?.ToLowerInvariant();
        var manager = QuoteRequestRules.Optional(command.ManagerName);
        if (email is null || !QuoteRequestRules.IsEmail(email) || manager is null || manager.Length > QuoteRequestRules.NameLength ||
            manager.Any(char.IsControl) || SiteOrderRules.Phone(command.Phone) is not { } phone || command.Password is not { Length: >= 8 and <= 128 })
        {
            return Result<Guid>.Failure(PartnerErrors.ApplicationInvalid);
        }

        var created = Tenant.CreatePartner(command.Key, command.Name, command.Cnpj, clock.GetUtcNow());
        if (!created.IsSuccess) return Result<Guid>.Failure(created.Error);
        var partner = created.Value;

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var opened = await address.OpenAsync(partner, born => born with { IsActive = false, AwaitingApproval = true, Contact = phone }, cancellationToken);
        if (!opened.IsSuccess) return Result<Guid>.Failure(opened.Error);
        var account = await managers.ProvisionAsync(partner.Id, email, manager, command.Password, cancellationToken);
        if (!account.IsSuccess) return Result<Guid>.Failure(account.Error);

        await audit.WriteAsync(new AuditRecord(Actor, partner.Id, "partner.applied", "tenant", partner.Id.Value.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
        await mails.AddAsync(SiteMailKind.PartnerApplied, partner.Id.Value, TimeSpan.Zero, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<Guid>.Success(partner.Id.Value);
    }
}
