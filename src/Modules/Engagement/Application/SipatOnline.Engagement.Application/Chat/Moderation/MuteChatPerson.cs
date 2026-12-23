using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Moderation;

/// <summary>A silenced person reads, and writes neither in the chat nor comments: it is one list for both.</summary>
public sealed class MuteChatPerson(
    ChatAccess access, IChatDirectory directory, IMuteList mutes, AuditedChange changes, AuditLines lines, TimeProvider clock)
    : IUseCase<MuteChatPersonCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(MuteChatPersonCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var viewer = found.Value;
        if (!await directory.MayModerateAsync(viewer, command.UserId, cancellationToken)) return ChatErrors.NoPerson;
        return await changes.KeepAsync(
            async token => ChangeTrace.When(
                await mutes.SetAsync(viewer.Tenant, command.UserId, command.Muted, viewer.User,
                    ChatWords.Short(command.Reason, ChatLimits.MuteReasonLength), clock.GetUtcNow(), token),
                lines.OnPerson(command.Muted ? ChatAuditActions.PersonMuted : ChatAuditActions.PersonUnmuted, command.UserId)),
            cancellationToken);
    }
}
