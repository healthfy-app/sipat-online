using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Draws.Board;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Urns;

/// <summary>Who is behind the numbers of <see cref="PreviewDraw"/>, by name, before anything is drawn.</summary>
public sealed class ListUrnAhead(UrnAheadReading urns) : IUseCase<UrnAheadQuery, Page<UrnPerson>>
{
    public async Task<Result<Page<UrnPerson>>> HandleAsync(UrnAheadQuery query, CancellationToken cancellationToken)
    {
        var ahead = await urns.ReadAsync(query.SipatEventId, query.DayId, DrawTerms.ScopeOf(query.UnitIds), cancellationToken);
        if (!ahead.IsSuccess) return ahead.Error;
        var urn = from candidate in ahead.Value.Candidates
                  let entry = candidate.EntryBy(query.Rule, query.Chances)
                  where entry is not null
                  select UrnPerson.Of(entry, candidate.Person);
        return Result<Page<UrnPerson>>.Success(UrnList.Of(urn, query.List));
    }
}
