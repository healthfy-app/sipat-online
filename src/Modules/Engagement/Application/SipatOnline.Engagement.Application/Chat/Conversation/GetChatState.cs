using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Application.Help;

namespace SipatOnline.Engagement.Application.Chat.Conversation;

/// <summary>Where the person is in the chat: whether it is on, the groups with what is new, the reports and the help.</summary>
public sealed class GetChatState(ChatAccess access, IChatDirectory directory, IChatPresence presence, IChatQueries queries, IHelpQueries help,
    ICurrentActor actor)
    : IUseCase<ChatStateQuery, ChatState>
{
    public async Task<Result<ChatState>> HandleAsync(ChatStateQuery query, CancellationToken cancellationToken)
    {
        var found = await access.ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return Result<ChatState>.Failure(found.Error);
        var viewer = found.Value;
        var picture = await directory.PictureAsync(viewer.User, cancellationToken);
        // the manager of the company's partner reads what its people asked (a forgotten password comes there); the support
        // of SIPAT Online is between the company and it, and they see none of that
        var partner = actor.IsInRole(PlatformRoles.ActingPartner);
        var channel = await help.ChannelAsync(
            new HelpViewer(viewer.Tenant, viewer.User, viewer.Operation && !partner, viewer.Reach, viewer.HelpEnabled, partner), cancellationToken);
        if (!viewer.Available)
            return Result<ChatState>.Success(new ChatState(false, false, false, viewer.Moderates, viewer.Operation, viewer.User, viewer.Name,
                picture, ChatLimits.NoticeVersion, 0, [], channel, viewer.Reach.WholeCompany));

        var accepted = viewer.Operation || await presence.AcceptedAsync(viewer.User, cancellationToken);
        var muted = !viewer.Operation && await presence.MutedAsync(viewer.User, cancellationToken);
        var groups = await queries.GroupsAsync(viewer, await directory.GroupsAsync(viewer, cancellationToken), cancellationToken);
        var reports = viewer.Moderates ? await queries.WaitingReportsAsync(viewer, cancellationToken) : 0;
        return Result<ChatState>.Success(new ChatState(true, accepted, muted, viewer.Moderates, viewer.Operation, viewer.User, viewer.Name,
            picture, ChatLimits.NoticeVersion, reports, groups, channel, viewer.Reach.WholeCompany));
    }
}
