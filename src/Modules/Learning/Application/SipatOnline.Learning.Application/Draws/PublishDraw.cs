using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>Shows the winners to the participants, once every round has its winner or was skipped. A published draw does not change.</summary>
public sealed class PublishDraw(DrawAccess access, IDrawStore store, DrawReading reading, TimeProvider clock) : IUseCase<PublishDrawCommand, DrawView>
{
    public async Task<Result<DrawView>> HandleAsync(PublishDrawCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawView>.Failure(manager.Error);
        var found = await access.RunningAsync(manager.Value, command.DrawId, cancellationToken);
        if (!found.IsSuccess) return Result<DrawView>.Failure(found.Error);
        if (DrawRules.Current(found.Value) is not null) return Result<DrawView>.Failure(DrawErrors.Unfinished);
        var now = clock.GetUtcNow();
        await store.SetStatusAsync(manager.Value.Company.Value, found.Value.Id, DrawStatus.Published, now, cancellationToken);
        await access.AuditAsync(manager.Value, found.Value.Id, "published", cancellationToken);
        return Result<DrawView>.Success(await reading.ViewAsync(manager.Value.Company.Value,
            found.Value with { Status = DrawStatus.Published, PublishedAt = now }, cancellationToken));
    }
}
