using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Comments.Threads;

/// <summary>
/// Tells the moderation about a comment. Discrimination, harassment and threats leave everyone's sight at once and are
/// kept as evidence, until the moderation decides.
/// </summary>
public sealed class ReportComment(CommentAccess access, CommentChanges changes, ICommentReports reports, TimeProvider clock) : IUseCase<ReportCommentCommand, Done>
{
    public Task<Result<Done>> HandleAsync(ReportCommentCommand command, CancellationToken cancellationToken) =>
        changes.HoldingAsync(command.CommentId, token => ReportAsync(command, token), cancellationToken);

    private async Task<Result<ChangeTrace>> ReportAsync(ReportCommentCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ReachedOpenAsync(command.CommentId, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var (viewer, comment) = found.Value;
        if (comment.AuthorId == viewer.User) return CommentErrors.OwnReport;

        var now = clock.GetUtcNow();
        var category = ReportCategory.Of(command.About);
        // the same person reports a comment once: asked again, the first report stays
        if (!await reports.TryAddAsync(new CommentReport(Guid.NewGuid(), viewer.Tenant, comment.Id, viewer.User, category, now), cancellationToken))
            return ChangeTrace.None;
        var serious = ReportCategory.IsSerious(category);
        // what the moderation already looked at and kept is not hidden again by another report
        comment.Reported(serious, serious && await reports.ReviewedAsync(comment.Id, cancellationToken), now);
        return await changes.KeepAsync(comment, CommentAuditActions.Reported, cancellationToken);
    }
}
