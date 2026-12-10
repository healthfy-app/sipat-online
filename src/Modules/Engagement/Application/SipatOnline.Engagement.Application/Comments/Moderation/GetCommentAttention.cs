using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>What waits for the moderation: open reports, and questions nobody of the company answered.</summary>
public sealed class GetCommentAttention(CommentAccess access, ICommentQueries queries) : IUseCase<CommentAttentionQuery, CommentAttention>
{
    public async Task<Result<CommentAttention>> HandleAsync(CommentAttentionQuery query, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        return found.IsSuccess
            ? Result<CommentAttention>.Success(await queries.AttentionAsync(found.Value, cancellationToken))
            : Result<CommentAttention>.Failure(found.Error);
    }
}
