using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// The partner's panel. Only the partner the request came for (its address, or the operation's header): a manager of
/// another partner, or anyone at a company's address, finds nothing here.
/// </summary>
public sealed class GetPartnerPanel(PartnerReach reach, IPartnerQueries partners, ITenantStore tenants, TimeProvider clock)
    : IUseCase<GetPartnerPanelQuery, PartnerPanel>
{
    public async Task<Result<PartnerPanel>> HandleAsync(GetPartnerPanelQuery query, CancellationToken cancellationToken)
    {
        var found = reach.Partner();
        if (!found.IsSuccess || await partners.NameAsync(found.Value, cancellationToken) is not { } name)
            return Result<PartnerPanel>.Failure(PartnerErrors.PanelNotFound);

        var now = clock.GetUtcNow();
        var cards = await partners.CompaniesAsync(found.Value, now, cancellationToken);
        return Result<PartnerPanel>.Success(new PartnerPanel(found.Value, name, cards.Count, cards.Sum(card => card.People),
            cards.Count(card => card.CurrentTrainingStartsAt <= now && card.CurrentTrainingEndsAt >= now), cards,
            (await tenants.FindAsync(new TenantId(found.Value), cancellationToken))?.CreatedAt, Prices));
    }

    /// <summary>The partner's table beside the site's, bracket by bracket: what it pays and what its customer would pay on the site.</summary>
    private static readonly IReadOnlyList<PartnerPriceRow> Prices =
    [
        .. PlanPrices.Brackets.Select(top => new PartnerPriceRow(top,
            [.. Enum.GetValues<CompanyPlan>().Select(plan => PlanPrices.Of(plan, top)!.Value.Value)],
            [.. Enum.GetValues<CompanyPlan>().Select(plan => PlanPrices.Of(plan, top, resale: true)!.Value.Value)]))
    ];
}
