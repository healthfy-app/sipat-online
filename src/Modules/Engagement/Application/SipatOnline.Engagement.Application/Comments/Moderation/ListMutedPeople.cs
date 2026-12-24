using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

public sealed class ListMutedPeople(CommentAccess access, ICommentQueries queries) : IUseCase<MutedPeopleQuery, IReadOnlyList<CommentMuted>>
{
    public async Task<Result<IReadOnlyList<CommentMuted>>> HandleAsync(MutedPeopleQuery query, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        return found.IsSuccess
            ? Result<IReadOnlyList<CommentMuted>>.Success(await queries.MutedAsync(found.Value, cancellationToken))
            : Result<IReadOnlyList<CommentMuted>>.Failure(found.Error);
    }
}
