using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Moderation;

/// <summary>The moderation looked at a report and left the message where it is.</summary>
public sealed class DismissChatReport(ChatAccess access, IChatPosts posts, IChatComplaints complaints, ChatAudit audit, TimeProvider clock)
    : IUseCase<DismissChatReportCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DismissChatReportCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var viewer = found.Value;
        var complaint = await complaints.FindAsync(command.ReportId, cancellationToken);
        var post = complaint is null || !await posts.ModeratedAsync(viewer, complaint.MessageId, cancellationToken) ? null
            : await posts.FindAsync(complaint.MessageId, cancellationToken);
        if (complaint is null || post is null) return ChatErrors.NoReport;
        if (post.AuthorId == viewer.User) return ChatErrors.OwnReport;
        if (complaint.IsOpen)
        {
            post.Dismissed(await complaints.OthersWaitAsync(post.Id, complaint.Id, cancellationToken));
            posts.Put(post);
            complaint.Resolve(viewer.User, clock.GetUtcNow());
            complaints.Put(complaint);
            await audit.MessageAsync(viewer, "chat.report.dismissed", complaint.MessageId, cancellationToken);
            await posts.SaveAsync(cancellationToken);
        }

        return Done.Success;
    }
}
