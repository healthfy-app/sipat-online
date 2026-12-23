using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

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
        if (DrawRules.Current(found.Value) is not null) return Result<DrawView>.Failure(DrawErrors.Unfinished);
        var draw = found.Value with { Status = DrawStatus.Published, PublishedAt = access.Now };
        var published = await access.ChangeAsync(
            manager.Value, "published",
            async token => await store.TryEndAsync(draw.TenantId, draw.Id, draw.Status, draw.PublishedAt, token) ? Result<PrizeDraw>.Success(draw) : DrawErrors.Closed,
            cancellationToken);
        return published.IsSuccess
            ? Result<DrawView>.Success(await reading.ViewAsync(draw.TenantId, draw, cancellationToken))
            : Result<DrawView>.Failure(published.Error);
    }
}
