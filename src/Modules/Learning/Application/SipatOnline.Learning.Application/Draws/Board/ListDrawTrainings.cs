using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Draws.Scheduling;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Application.Draws.Board;

/// <summary>
/// The trainings whoever manages sees, the one that ends last first, each with the draws of theirs: the ones set ahead in its
/// days (in the order they happen, with the moment of each) and the ones made by hand.
/// </summary>
public sealed class ListDrawTrainings(DrawAccess access, IReachedTrainings reached, IDrawDirectory directory, IDrawOutlines store, DrawReading reading,
    DrawSchedule schedule)
    : IUseCase<DrawTrainingsQuery, IReadOnlyList<DrawTrainingRow>>
{
    public async Task<Result<IReadOnlyList<DrawTrainingRow>>> HandleAsync(DrawTrainingsQuery query, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<IReadOnlyList<DrawTrainingRow>>.Failure(manager.Error);
        var tenantId = manager.Value.Company.Value;
        var visible = await reached.VisibleIdsAsync(tenantId, cancellationToken);
        var units = await reading.UnitNamesAsync(tenantId, cancellationToken);
        // the urns are counted, not read: the list shows only how many are in each
        var outlines = (await store.OfCompanyAsync(tenantId, cancellationToken)).Where(item => manager.Value.Owns(item.Draw.UnitIds)).ToArray();
        var urnPeople = outlines.ToDictionary(item => item.Draw.Id, item => item.UrnPeople);
        var draws = outlines.Select(item => item.Draw).ToLookup(draw => draw.SipatEventId);
        var trainings = (await directory.TrainingsAsync(tenantId, cancellationToken))
            .Where(training => visible is null || visible.Contains(training.Id))
            .OrderByDescending(training => training.EndsAt)
            .ToArray();
        var rows = new List<DrawTrainingRow>(trainings.Length);
        foreach (var training in trainings)
        {
            // the days are read only for a training with draws set ahead
            var days = draws[training.Id].Any(draw => draw.IsScheduled) ? await schedule.DaysAsync(training.Id, cancellationToken) : null;
            var summaries = draws[training.Id].Select(draw => new DrawSummary(draw.Id, draw.Status, draw.Mode,
                    draw.UnitIds.Select(unit => units.TryGetValue(unit, out var name) ? name : string.Empty).ToArray(),
                    urnPeople[draw.Id], draw.CreatedAt, draw.PublishedAt, draw.Name,
                    days is not null && draw.DayId is { } day && days.TryGetValue(day, out var found) ? found.Number : null,
                    days is null ? null : draw.MomentOn(days), draw.Prizes))
                .OrderBy(summary => summary.ScheduledAt ?? summary.CreatedAt)
                .ToArray();
            rows.Add(new DrawTrainingRow(training.Id, training.Title, training.StartsAt, training.EndsAt, summaries));
        }

        return Result<IReadOnlyList<DrawTrainingRow>>.Success(rows);
    }
}
