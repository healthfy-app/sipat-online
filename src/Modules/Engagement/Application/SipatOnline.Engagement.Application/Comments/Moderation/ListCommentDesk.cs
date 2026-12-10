using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

public sealed class ListCommentDesk(CommentAccess access, ICommentQueries queries) : IUseCase<CommentDeskQuery, CommentDesk>
{
    public async Task<Result<CommentDesk>> HandleAsync(CommentDeskQuery query, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        return found.IsSuccess
            ? Result<CommentDesk>.Success(await queries.DeskAsync(found.Value, query.Filter, cancellationToken))
            : Result<CommentDesk>.Failure(found.Error);
    }
}
