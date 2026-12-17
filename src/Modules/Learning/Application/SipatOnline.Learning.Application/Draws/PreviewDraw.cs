using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>Before starting: each unit within reach, with who the rule would put in the urn. Nothing is kept.</summary>
public sealed class PreviewDraw(DrawAccess access, DrawUrn urn, IDrawDirectory directory) : IUseCase<DrawPreviewQuery, DrawPreview>
{
    public async Task<Result<DrawPreview>> HandleAsync(DrawPreviewQuery query, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawPreview>.Failure(manager.Error);
        var candidates = await urn.CandidatesAsync(manager.Value, query.SipatEventId, PeopleScope.Everyone, cancellationToken);
        if (!candidates.IsSuccess) return Result<DrawPreview>.Failure(candidates.Error);
        var reach = manager.Value.Reach;
        var units = (await directory.UnitsAsync(manager.Value.Company.Value, cancellationToken))
            .Where(unit => reach.Covers(unit.Id)).Select(unit => (Id: (Guid?)unit.Id, unit.Name)).ToList();
        // who has no unit only goes into the urn of the whole company
        if (reach.WholeCompany && candidates.Value.Any(candidate => candidate.Person.UnitId is null)) units.Add((null, "Sem unidade"));
        var byUnit = candidates.Value.ToLookup(candidate => candidate.Person.UnitId);
        IReadOnlyList<DrawPreviewUnit> rows = units.Select(unit =>
        {
            var people = byUnit[unit.Id].ToArray();
            var eligible = people.Where(candidate => DrawRules.Eligible(candidate.DaysDone, candidate.DaysTotal, query.Rule)).ToArray();
            return new DrawPreviewUnit(unit.Id, unit.Name, people.Length, eligible.Length,
                eligible.Sum(candidate => DrawRules.Weight(candidate.DaysDone, query.Chances)));
        }).ToArray();
        return Result<DrawPreview>.Success(new DrawPreview(reach.WholeCompany, rows));
    }
}
