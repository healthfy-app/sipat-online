using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Application.Comments;

namespace SipatOnline.Engagement.Application.Chat.Moderation;

/// <summary>A silenced person reads, and writes neither in the chat nor comments: it is one list for both.</summary>
public sealed class MuteChatPerson(ChatAccess access, IChatDirectory directory, IMuteList mutes, IChatPosts posts, ChatAudit audit, TimeProvider clock)
    : IUseCase<MuteChatPersonCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(MuteChatPersonCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var viewer = found.Value;
        if (!await directory.MayModerateAsync(viewer, command.UserId, cancellationToken)) return Result<bool>.Failure(ChatErrors.NoPerson);
        if (!await mutes.SetAsync(viewer.Tenant, command.UserId, command.Muted, viewer.User, ChatWords.Short(command.Reason, ChatLimits.MuteReasonLength),
                clock.GetUtcNow(), cancellationToken))
            return Result<bool>.Success(true);
        await audit.PersonAsync(viewer, command.Muted ? "chat.person.muted" : "chat.person.unmuted", command.UserId, cancellationToken);
        await posts.SaveAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
