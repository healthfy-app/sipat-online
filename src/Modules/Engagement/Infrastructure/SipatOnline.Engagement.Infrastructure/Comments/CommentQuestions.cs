using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;


namespace SipatOnline.Engagement.Infrastructure.Comments;

internal static class CommentQuestions
{
    /// <summary>The questions of the participants that nobody of the company, nor the operation, answered yet.</summary>
    public static IQueryable<VideoCommentEntity> Unanswered(this IQueryable<VideoCommentEntity> roots, PlatformDbContext db) =>
        roots.Where(item => !item.FromCompany && !item.FromOperation && item.Body.Contains("?") &&
            !db.VideoComments.Any(reply => reply.ParentId == item.Id && (reply.FromCompany || reply.FromOperation) && reply.RemovedAt == null));
}
