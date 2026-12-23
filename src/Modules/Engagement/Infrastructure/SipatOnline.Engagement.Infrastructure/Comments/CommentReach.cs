using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>
/// The comments of the people who moderates reaches. The company is the one of the address: the global filter keeps the
/// others' comments out. The people are not under it, so they are looked up in the company.
/// </summary>
public sealed class CommentReach(PlatformDbContext db)
{
    /// <param name="withCompany">With what the company itself, or the operation, said.</param>
    public IQueryable<VideoCommentEntity> Reached(IQueryable<VideoCommentEntity> comments, CommentViewer viewer, bool withCompany = false)
    {
        var reached = viewer.Reach.Narrow(PeopleScope.Everyone);
        return withCompany && !reached.IsEveryone
            ? comments.Where(item => item.FromCompany || item.FromOperation || Authors(viewer, reached).Contains(item.AuthorId))
            : Of(comments, viewer, reached);
    }

    public IQueryable<VideoCommentEntity> Of(IQueryable<VideoCommentEntity> comments, CommentViewer viewer, PeopleScope scope)
    {
        if (scope.IsEveryone) return comments;
        var authors = Authors(viewer, scope);
        return comments.Where(item => authors.Contains(item.AuthorId));
    }

    private IQueryable<Guid> Authors(CommentViewer viewer, PeopleScope scope) => db.Users.OfCompany(viewer.Tenant).Within(scope).Select(user => user.Id);
}
