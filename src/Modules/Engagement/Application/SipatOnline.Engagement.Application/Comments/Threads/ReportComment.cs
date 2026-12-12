using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Comments.Threads;

/// <summary>
/// Tells the moderation about a comment. Discrimination, harassment and threats leave everyone's sight at once and are
/// kept as evidence, until the moderation decides.
/// </summary>
public sealed class ReportComment(CommentAccess access, ICommentStore comments, ICommentReports reports, ICommentTotals totals, CommentAudit audit, TimeProvider clock)
    : IUseCase<ReportCommentCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ReportCommentCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ReachedAsync(command.CommentId, cancellationToken);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var (viewer, comment) = found.Value;
        if (comment.AuthorId == viewer.User) return Result<bool>.Failure(CommentErrors.OwnReport);
        if (await reports.ReportedByAsync(comment.Id, viewer.User, cancellationToken)) return Result<bool>.Success(true);

        var now = clock.GetUtcNow();
        var category = ReportCategory.Of(command.About);
        var serious = ReportCategory.IsSerious(category);
        // what the moderation already looked at and kept is not hidden again by another report
        comment.Reported(serious, serious && await reports.ReviewedAsync(comment.Id, cancellationToken), now);
        comments.Put(comment);
        reports.Add(new CommentReport(Guid.NewGuid(), viewer.Tenant, comment.Id, viewer.User, category, now));
        await audit.CommentAsync(viewer, "comment.reported", comment.Id, cancellationToken);
        await reports.SaveAsync(cancellationToken);
        totals.Forget(comment);
        return Result<bool>.Success(true);
    }
}
