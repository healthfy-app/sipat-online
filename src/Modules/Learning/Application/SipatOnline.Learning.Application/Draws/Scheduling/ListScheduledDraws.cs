using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Scheduling;

/// <summary>The draws set ahead in one training (waiting or already drawn), for its days in Conteúdos, in the order they happen.</summary>
public sealed class ListScheduledDraws(DrawAccess access, ProgramAccess programs, IDrawStore store, DrawReading reading)
    : IUseCase<ScheduledDrawsQuery, IReadOnlyList<DrawView>>
{
    public async Task<Result<IReadOnlyList<DrawView>>> HandleAsync(ScheduledDrawsQuery query, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<IReadOnlyList<DrawView>>.Failure(manager.Error);
        var training = await programs.FindAsync(query.SipatEventId, changes: false, cancellationToken);
        if (!training.IsSuccess) return Result<IReadOnlyList<DrawView>>.Failure(training.Error);
        var tenantId = manager.Value.Company.Value;
        var draws = (await store.ListAsync(tenantId, query.SipatEventId, cancellationToken))
            .Where(draw => draw.IsScheduled && draw.Status != DrawStatus.Cancelled && manager.Value.Owns(draw.UnitIds)).ToArray();
        // units, trainings, people and days read once for every draw, not once for each
        var views = await reading.ViewsAsync(tenantId, draws, cancellationToken);
        return Result<IReadOnlyList<DrawView>>.Success(views.OrderBy(view => view.ScheduledAt ?? DateTimeOffset.MaxValue).ThenBy(view => view.Name).ToArray());
    }
}
