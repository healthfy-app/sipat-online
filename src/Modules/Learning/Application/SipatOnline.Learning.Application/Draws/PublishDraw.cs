using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>Shows the winners to the participants, once every round has its winner or was skipped. A published draw does not change.</summary>
public sealed class PublishDraw(DrawAccess access, IDrawStore store, DrawReading reading) : IUseCase<PublishDrawCommand, DrawView>
{
    public async Task<Result<DrawView>> HandleAsync(PublishDrawCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawView>.Failure(manager.Error);
        var found = await access.RunningAsync(manager.Value, command.DrawId, cancellationToken);
        if (!found.IsSuccess) return Result<DrawView>.Failure(found.Error);
        var draw = found.Value.Publish(access.Now);
        if (!draw.IsSuccess) return Result<DrawView>.Failure(draw.Error);

        var (tenantId, shown) = (draw.Value.TenantId, draw.Value);
        var published = await access.ChangeAsync(
            manager.Value, "published",
            async token => await store.TryEndAsync(tenantId, shown.Id, shown.Status, shown.PublishedAt, token) ? draw : DrawErrors.Closed,
            cancellationToken);
        return published.IsSuccess
            ? Result<DrawView>.Success(await reading.ViewAsync(tenantId, shown, cancellationToken))
            : Result<DrawView>.Failure(published.Error);
    }
}
