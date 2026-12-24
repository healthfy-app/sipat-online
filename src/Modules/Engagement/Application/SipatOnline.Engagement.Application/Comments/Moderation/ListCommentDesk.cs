using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>The moderation's list: one page of the comments the filter asks for, and how many there are of each kind.</summary>
public sealed class ListCommentDesk(CommentAccess access, ICommentQueries queries) : IUseCase<CommentDeskQuery, CommentDesk>
{
    public async Task<Result<CommentDesk>> HandleAsync(CommentDeskQuery query, CancellationToken cancellationToken)
    {
        var found = await access.DeskReaderAsync(cancellationToken);
        return found.IsSuccess
            ? Result<CommentDesk>.Success(await queries.DeskAsync(found.Value, query.Filter, cancellationToken))
            : Result<CommentDesk>.Failure(found.Error);
    }
}
