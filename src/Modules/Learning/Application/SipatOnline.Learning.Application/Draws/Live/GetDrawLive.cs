using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws.Live;

/// <summary>The draw's screen for who manages it (the big screen): the whole draw, with every urn of it. One of units out of reach is as if it did not exist.</summary>
public sealed class GetDrawLive(DrawAccess access, DrawLiveReading live) : IUseCase<DrawLiveQuery, DrawLive>
{
    public async Task<Result<DrawLive>> HandleAsync(DrawLiveQuery query, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawLive>.Failure(manager.Error);
        return await live.BoardAsync(manager.Value.Company.Value, query.DrawId, cancellationToken) is { } board && manager.Value.Owns(board.Draw.UnitIds)
            ? Result<DrawLive>.Success(live.Show(board, DrawAddresses.Administration, null))
            : Result<DrawLive>.Failure(DrawErrors.NotFound);
    }
}
