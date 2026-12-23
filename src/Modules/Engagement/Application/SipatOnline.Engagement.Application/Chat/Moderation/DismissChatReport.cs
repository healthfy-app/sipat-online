using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Moderation;

/// <summary>The moderation looked at a report and left the message where it is.</summary>
public sealed class DismissChatReport(
    ChatAccess access, IChatPosts posts, IChatComplaints complaints, AuditedChange changes, AuditLines lines, TimeProvider clock)
    : IUseCase<DismissChatReportCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DismissChatReportCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        return found.IsSuccess
            ? await changes.KeepAsync(token => DismissAsync(found.Value, command.ReportId, token), cancellationToken)
            : found.Error;
    }

    private async Task<Result<ChangeTrace>> DismissAsync(ChatViewer viewer, Guid reportId, CancellationToken cancellationToken)
    {
        var complaint = await complaints.FindAsync(reportId, cancellationToken);
        if (complaint is null || !await posts.ModeratedAsync(viewer, complaint.MessageId, cancellationToken)) return ChatErrors.NoReport;
        var post = await posts.HoldAsync(complaint.MessageId, cancellationToken);
        if (post is null) return ChatErrors.NoReport;
        if (post.AuthorId == viewer.User) return ChatErrors.OwnReport;

        // already over, or decided by someone else while the message was waited for
        if (!complaint.Resolve(viewer.User, clock.GetUtcNow()) || !await complaints.SettleAsync(complaint, cancellationToken)) return ChangeTrace.None;
        post.Dismissed(await complaints.OthersWaitAsync(post.Id, complaint.Id, cancellationToken));
        await posts.UpdateAsync(post, cancellationToken);
        return ChangeTrace.Of(lines.OnMessage(ChatAuditActions.ReportDismissed, post.Id));
    }
}
