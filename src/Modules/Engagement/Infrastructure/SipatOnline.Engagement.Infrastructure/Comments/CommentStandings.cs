using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>Where the comments stand for who moderates, said once: a list of the desk and the number beside it never disagree.</summary>
internal static class CommentStandings
{
    public static IQueryable<CommentStanding> Standing(this IQueryable<VideoCommentEntity> comments, PlatformDbContext db) => comments.Select(item => new CommentStanding
    {
        Comment = item,
        InSight = item.ParentId == null && item.RemovedAt == null && item.HiddenAt == null,
        // the column first: the few questions have an index of their own
        Waiting = item.IsQuestion && item.RemovedAt == null && item.HiddenAt == null &&
            !db.VideoComments.Any(reply => reply.ParentId == item.Id && (reply.FromCompany || reply.FromOperation) && reply.RemovedAt == null),
        Reported = db.VideoCommentReports.Any(report => report.CommentId == item.Id && report.ResolvedAt == null),
        Removed = item.RemovedAt != null
    });
}
