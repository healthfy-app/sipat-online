using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// A manager opens the partner's demonstration company: one, free, in the fullest plan and with room for a few people, to
/// show the platform to whoever the partner is selling to. It is marked as a demonstration, so the operation's numbers
/// leave it out, and it is the partner's from the start: the manager enters it like any company of its own.
/// </summary>
public sealed class OpenPartnerDemo(
    ActingPartner acting,
    IPartnerQueries partners,
    NewAddress address,
    AuditedChange audited,
    AuditLines lines,
    TimeProvider clock) : IUseCase<OpenPartnerDemoCommand, Guid>
{
    /// <summary>How many people a demonstration holds: enough to show it, not to run a SIPAT on it.</summary>
    public const int People = 20;

    public async Task<Result<Guid>> HandleAsync(OpenPartnerDemoCommand command, CancellationToken cancellationToken)
    {
        if (await acting.ManagedAsync(cancellationToken) is not { } partner) return Result<Guid>.Failure(PartnerErrors.PanelNotFound);

        var now = clock.GetUtcNow();
        if ((await partners.CompaniesAsync(partner.Id.Value, now, cancellationToken)).Any(card => card.IsDemo))
            return Result<Guid>.Failure(PartnerErrors.DemoExists);

        var created = Tenant.Create(command.Key, command.Name, now);
        if (!created.IsSuccess) return Result<Guid>.Failure(created.Error);
        var demo = created.Value;
        var linked = demo.LinkToPartner(partner);
        if (!linked.IsSuccess) return Result<Guid>.Failure(linked.Error);

        var opened = await audited.RunAsync(
            token => address.OpenAsync(demo, born => born with { Plan = CompanyPlan.Diamante, MaxPeople = People, IsDemo = true }, token),
            _ => lines.In(demo.Id, PartnerAuditActions.DemoOpened, CompanyAuditActions.Subject, partner.Id.Value), cancellationToken);
        return opened.Map(_ => demo.Id.Value);
    }
}
