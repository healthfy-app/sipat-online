using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>One draw as who runs it sees it: its rules, the urn, the prizes and each round.</summary>
public sealed class GetDraw(DrawAccess access, DrawReading reading) : IUseCase<DrawQuery, DrawView>
{
    public async Task<Result<DrawView>> HandleAsync(DrawQuery query, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawView>.Failure(manager.Error);
        var draw = await access.DrawAsync(manager.Value, query.DrawId, cancellationToken);
        return draw.IsSuccess
            ? Result<DrawView>.Success(await reading.ViewAsync(manager.Value.Company.Value, draw.Value, cancellationToken))
            : Result<DrawView>.Failure(draw.Error);
    }
}
