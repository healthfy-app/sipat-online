using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Chat.Moderation;

/// <summary>
/// Tells the moderation about a message. Discrimination, harassment and threats leave everyone's sight at once and are
/// kept as evidence, until the moderation decides.
/// </summary>
public sealed class ReportChatMessage(ChatAccess access, IChatPosts posts, IChatComplaints complaints, ChatAudit audit, TimeProvider clock)
    : IUseCase<ReportChatMessageCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ReportChatMessageCommand command, CancellationToken cancellationToken)
    {
        var found = await access.OpenViewerAsync(cancellationToken);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var viewer = found.Value;
        var post = await posts.FindAsync(command.MessageId, cancellationToken);
        if (post is null || post.RemovedAt is not null || !await access.SeesAsync(viewer, post.UnitId, cancellationToken)) return Result<bool>.Failure(ChatErrors.NoMessage);
        if (await complaints.ReportedByAsync(post.Id, viewer.User, cancellationToken)) return Result<bool>.Success(true);

        var category = ReportCategory.Of(command.About);
        var serious = ReportCategory.IsSerious(category);
        post.Reported(serious, serious && await complaints.ReviewedAsync(post.Id, cancellationToken), clock.GetUtcNow());
        posts.Put(post);
        complaints.Add(new ChatComplaint(Guid.NewGuid(), viewer.Tenant, post.Id, viewer.User, category,
            ChatWords.Short(command.Reason, ChatLimits.ReportReasonLength), clock.GetUtcNow()));
        await audit.MessageAsync(viewer, "chat.message.reported", post.Id, cancellationToken);
        await posts.SaveAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
