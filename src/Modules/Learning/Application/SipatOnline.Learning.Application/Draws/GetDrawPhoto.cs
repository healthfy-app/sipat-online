using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>The photo of a prize, for who runs the draw (only of the units they reach).</summary>
public sealed class GetDrawPhoto(DrawAccess access, IDrawStore store) : IUseCase<DrawPhotoQuery, DrawPhoto>
{
    public async Task<Result<DrawPhoto>> HandleAsync(DrawPhotoQuery query, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawPhoto>.Failure(manager.Error);
        var draw = await access.DrawAsync(manager.Value, query.DrawId, cancellationToken);
        if (!draw.IsSuccess) return Result<DrawPhoto>.Failure(draw.Error);
        return await store.PhotoAsync(manager.Value.Company.Value, query.DrawId, query.Prize, cancellationToken) is { } photo
            ? Result<DrawPhoto>.Success(photo)
            : Result<DrawPhoto>.Failure(DrawErrors.NotFound);
    }
}
