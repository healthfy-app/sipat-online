using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Observation;

/// <summary>The answers of a comment as the company's participants read them, for the operation to look at.</summary>
public sealed class ListObservedReplies(CommentAccess access, ICommentQueries queries) : IUseCase<ObservedRepliesQuery, IReadOnlyList<VideoComment>>
{
    public async Task<Result<IReadOnlyList<VideoComment>>> HandleAsync(ObservedRepliesQuery query, CancellationToken cancellationToken)
    {
        var found = await access.ObservedAsync(query.CommentId, cancellationToken);
        return found.IsSuccess
            ? Result<IReadOnlyList<VideoComment>>.Success(await queries.RepliesAsync(found.Value.Viewer, query.CommentId, query.After, cancellationToken))
            : Result<IReadOnlyList<VideoComment>>.Failure(found.Error);
    }
}
