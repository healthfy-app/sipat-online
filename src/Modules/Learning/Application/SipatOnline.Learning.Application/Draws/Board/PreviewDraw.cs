using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Draws.Scheduling;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Learning.Application.Draws.Board;

/// <summary>
/// Before starting, or while setting a draw ahead: each unit within reach, with who the rule would put in the urn (on a
/// day, counting the days up to it), and the days of the training. A training not published yet has nobody in it: its
/// units come with no one. Nothing is kept.
/// </summary>
public sealed class PreviewDraw(DrawAccess access, ProgramAccess programs, DrawUrn urn, IDrawDirectory directory, DrawSchedule schedule) : IUseCase<DrawPreviewQuery, DrawPreview>
{
    public async Task<Result<DrawPreview>> HandleAsync(DrawPreviewQuery query, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawPreview>.Failure(manager.Error);
        int? upToDay = null;
        // a training within reach is one a draw can be set in, published or not: its days come with the urn
        var within = await programs.FindAsync(query.SipatEventId, changes: false, cancellationToken) is { IsSuccess: true };
        if (query.DayId is not null && !within) return Result<DrawPreview>.Failure(DrawErrors.TrainingNotFound);
        var days = within ? await schedule.DaysAsync(query.SipatEventId, cancellationToken) : null;
        if (query.DayId is { } dayId && days is not null && days.TryGetValue(dayId, out var day)) upToDay = day.Number;
        var found = await urn.CandidatesAsync(manager.Value, query.SipatEventId, PeopleScope.Everyone, cancellationToken, upToDay);
        if (!found.IsSuccess && (!within || found.Error != DrawErrors.TrainingNotFound)) return Result<DrawPreview>.Failure(found.Error);
        var candidates = found.IsSuccess ? found.Value : [];
        var reach = manager.Value.Reach;
        var units = (await directory.UnitsAsync(manager.Value.Company.Value, cancellationToken))
            .Where(unit => reach.Covers(unit.Id)).Select(unit => (Id: (Guid?)unit.Id, unit.Name)).ToList();
        // who has no unit only goes into the urn of the whole company
        if (reach.WholeCompany && candidates.Any(candidate => candidate.Person.UnitId is null)) units.Add((null, DrawWords.NoUnit));
        var byUnit = candidates.ToLookup(candidate => candidate.Person.UnitId);
        IReadOnlyList<DrawPreviewUnit> rows = units.Select(unit =>
        {
            var people = byUnit[unit.Id].ToArray();
            var eligible = people.Where(candidate => candidate.Days.Meet(query.Rule)).ToArray();
            return new DrawPreviewUnit(unit.Id, unit.Name, people.Length, eligible.Length,
                eligible.Sum(candidate => candidate.Days.Chances(query.Chances)));
        }).ToArray();
        return Result<DrawPreview>.Success(new DrawPreview(reach.WholeCompany, rows, days is null ? [] : days.Values.OrderBy(item => item.Number).ToArray()));
    }
}
