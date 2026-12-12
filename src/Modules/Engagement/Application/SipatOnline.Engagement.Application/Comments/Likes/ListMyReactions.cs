using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The marks of what the person liked, on their list of videos.</summary>
public sealed class ListMyReactions(CommentAccess access, IVideoLikeStore likes) : IUseCase<MyReactionsQuery, IReadOnlyList<MyVideoReaction>>
{
    public async Task<Result<IReadOnlyList<MyVideoReaction>>> HandleAsync(MyReactionsQuery query, CancellationToken cancellationToken)
    {
        var found = await access.ViewerAsync(cancellationToken);
        return found.IsSuccess
            ? Result<IReadOnlyList<MyVideoReaction>>.Success(await likes.MineAsync(found.Value, cancellationToken))
            : Result<IReadOnlyList<MyVideoReaction>>.Failure(found.Error);
    }
}
