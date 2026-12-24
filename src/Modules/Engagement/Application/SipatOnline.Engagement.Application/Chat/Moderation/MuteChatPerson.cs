using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Mutes;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Mutes;

namespace SipatOnline.Engagement.Application.Chat.Moderation;

/// <summary>Silences a person of the company from the chat, or lets them write again: see <see cref="SetMute"/>.</summary>
public sealed class MuteChatPerson(ChatAccess access, SetMute mute) : IUseCase<MuteChatPersonCommand, Done>
{
    private static readonly MuteRefusals Refusals = new(ChatErrors.MuteSelf, ChatErrors.NoPerson);

    public async Task<Result<Done>> HandleAsync(MuteChatPersonCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var viewer = found.Value;
        var reason = ChatWords.Short(command.Reason, ChatLimits.MuteReasonLength);
        return await mute.SetAsync(new MuteOrder(viewer.Tenant, viewer.User, viewer.Reach, command.UserId, command.Muted, reason), Refusals, cancellationToken);
    }
}
