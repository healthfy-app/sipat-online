using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Threads;

public sealed class ListCommentReplies(CommentAccess access, ICommentQueries queries) : IUseCase<CommentRepliesQuery, IReadOnlyList<VideoComment>>
{
    public async Task<Result<IReadOnlyList<VideoComment>>> HandleAsync(CommentRepliesQuery query, CancellationToken cancellationToken)
    {
        var found = await access.ReachedAsync(query.CommentId, cancellationToken);
        return found.IsSuccess
            ? Result<IReadOnlyList<VideoComment>>.Success(await queries.RepliesAsync(found.Value.Viewer, query.CommentId, query.After, cancellationToken))
            : Result<IReadOnlyList<VideoComment>>.Failure(found.Error);
    }
}
