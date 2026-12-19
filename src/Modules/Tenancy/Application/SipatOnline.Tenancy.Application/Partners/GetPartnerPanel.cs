using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// The partner's panel. Only the partner the request came for (its address, or the operation's header): a manager of
/// another partner, or anyone at a company's address, finds nothing here.
/// </summary>
public sealed class GetPartnerPanel(PartnerReach reach, IPartnerQueries partners, TimeProvider clock)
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
            cards.Count(card => card.CurrentTrainingStartsAt <= now && card.CurrentTrainingEndsAt >= now), cards));
    }
}
