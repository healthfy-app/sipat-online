using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Chat.Moderation;

/// <summary>
/// Tells the moderation about a message. Discrimination, harassment and threats leave everyone's sight at once and are
/// kept as evidence, until the moderation decides.
/// </summary>
public sealed class ReportChatMessage(
    ChatAccess access, IChatPosts posts, IChatComplaints complaints, AuditedChange changes, AuditLines lines, TimeProvider clock)
    : IUseCase<ReportChatMessageCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ReportChatMessageCommand command, CancellationToken cancellationToken)
    {
        var found = await access.OpenViewerAsync(cancellationToken);
        return found.IsSuccess ? await changes.KeepAsync(token => ReportAsync(found.Value, command, token), cancellationToken) : found.Error;
    }

    private async Task<Result<ChangeTrace>> ReportAsync(ChatViewer viewer, ReportChatMessageCommand command, CancellationToken cancellationToken)
    {
        var post = await posts.HoldAsync(command.MessageId, cancellationToken);
        if (post is null || post.RemovedAt is not null || !await access.SeesAsync(viewer, post.UnitId, cancellationToken)) return ChatErrors.NoMessage;
        if (post.AuthorId == viewer.User) return ChatErrors.OwnReport;

        var now = clock.GetUtcNow();
        var category = ReportCategory.Of(command.About);
        var grounds = new ChatComplaintGrounds(category, ChatWords.Short(command.Reason, ChatLimits.ReportReasonLength));
        var complaint = new ChatComplaint(Guid.NewGuid(), viewer.Tenant, post.Id, viewer.User, grounds, now, ChatComplaintDecision.None);
        // the same person reports a message once: asked again, the first report stays
        if (!await complaints.TryAddAsync(complaint, cancellationToken)) return ChangeTrace.None;
        if (ReportCategory.IsSerious(category))
        {
            post.Reported(serious: true, await complaints.ReviewedAsync(post.Id, cancellationToken), now);
            await posts.UpdateAsync(post, cancellationToken);
        }

        return ChangeTrace.Of(lines.OnMessage(ChatAuditActions.MessageReported, post.Id));
    }
}
