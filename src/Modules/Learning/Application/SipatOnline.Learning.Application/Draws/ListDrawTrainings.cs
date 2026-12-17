using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>The trainings whoever manages sees, ending soonest first, each with the draws of theirs made at its end.</summary>
public sealed class ListDrawTrainings(DrawAccess access, ILearningStore learningStore, IDrawDirectory directory, IDrawStore store, DrawReading reading)
    : IUseCase<DrawTrainingsQuery, IReadOnlyList<DrawTrainingRow>>
{
    public async Task<Result<IReadOnlyList<DrawTrainingRow>>> HandleAsync(DrawTrainingsQuery query, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<IReadOnlyList<DrawTrainingRow>>.Failure(manager.Error);
        var tenantId = manager.Value.Company.Value;
        var visible = await learningStore.VisibleTrainingsAsync(manager.Value.Company, cancellationToken);
        var units = await reading.UnitNamesAsync(tenantId, cancellationToken);
        var draws = (await store.ListAsync(tenantId, null, cancellationToken)).Where(draw => manager.Value.Owns(draw.UnitIds)).ToLookup(draw => draw.SipatEventId);
        IReadOnlyList<DrawTrainingRow> rows = (await directory.TrainingsAsync(tenantId, cancellationToken))
            .Where(training => visible is null || visible.Contains(training.Id))
            .OrderByDescending(training => training.EndsAt)
            .Select(training => new DrawTrainingRow(training.Id, training.Title, training.StartsAt, training.EndsAt,
                draws[training.Id].Select(draw => new DrawSummary(draw.Id, draw.Status, draw.Mode,
                    draw.UnitIds.Select(unit => units.TryGetValue(unit, out var name) ? name : string.Empty).ToArray(),
                    draw.Entries.Count, draw.CreatedAt, draw.PublishedAt)).ToArray()))
            .ToArray();
        return Result<IReadOnlyList<DrawTrainingRow>>.Success(rows);
    }
}
