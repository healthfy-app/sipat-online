using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Draws.Urns;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Board;

/// <summary>
/// Before starting, or while setting a draw ahead: each unit within reach, with who the rule would put in the urn (on a
/// day, counting the days up to it), and the days of the training. A training not published yet has nobody in it: its
/// units come with no one. Nothing is kept.
/// </summary>
public sealed class PreviewDraw(UrnAheadReading urns, IDrawDirectory directory) : IUseCase<DrawPreviewQuery, DrawPreview>
{
    public async Task<Result<DrawPreview>> HandleAsync(DrawPreviewQuery query, CancellationToken cancellationToken)
    {
        var ahead = await urns.ReadAsync(query.SipatEventId, query.DayId, PeopleScope.Everyone, cancellationToken);
        if (!ahead.IsSuccess) return ahead.Error;
        var (manager, candidates, days) = ahead.Value;
        var units = (await directory.UnitsAsync(manager.Company.Value, cancellationToken))
            .Where(unit => manager.Reach.Covers(unit.Id)).Select(unit => (Id: (Guid?)unit.Id, unit.Name)).ToList();
        // who has no unit only goes into the urn of the whole company
        if (manager.Reach.WholeCompany && candidates.Any(candidate => candidate.Person.UnitId is null)) units.Add((null, DrawWords.NoUnit));
        var byUnit = candidates.ToLookup(candidate => candidate.Person.UnitId);
        IReadOnlyList<DrawPreviewUnit> rows = units.Select(unit =>
        {
            var urn = byUnit[unit.Id].Select(candidate => candidate.EntryBy(query.Rule, query.Chances)).OfType<DrawEntry>().ToArray();
            return new DrawPreviewUnit(unit.Id, unit.Name, byUnit[unit.Id].Count(), urn.Length, urn.Sum(entry => entry.Chances));
        }).ToArray();
        return Result<DrawPreview>.Success(new DrawPreview(manager.Reach.WholeCompany, rows, days));
    }
}
