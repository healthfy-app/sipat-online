using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Chat.Conversation;

/// <summary>
/// Where the person is in the chat: whether it is on, the groups with what is new, the reports and the help. Asked every
/// minute by every page open, so it reads the person, the company and how they stand in one go, and the groups in another.
/// </summary>
public sealed class GetChatState(ChatAccess access, IChatQueries queries, HelpChannel help, ICurrentActor actor)
    : IUseCase<ChatStateQuery, ChatState>
{
    public async Task<Result<ChatState>> HandleAsync(ChatStateQuery query, CancellationToken cancellationToken)
    {
        var found = await access.SeatAsync(cancellationToken);
        if (!found.IsSuccess) return Result<ChatState>.Failure(found.Error);
        var (viewer, standing) = found.Value;
        // the manager of the company's partner reads what its people asked (a forgotten password comes there); the support
        // of SIPAT Online is between the company and it, and they see none of that
        var partner = actor.IsInRole(PlatformRoles.ActingPartner);
        var channel = await help.OfAsync(
            new HelpViewer(viewer.Tenant, viewer.User, viewer.Operation && !partner, viewer.Reach, viewer.HelpEnabled, partner), cancellationToken);
        if (!viewer.Available)
            return Result<ChatState>.Success(new ChatState(false, false, false, viewer.Moderates, viewer.Operation, viewer.User, viewer.Name,
                standing.Picture, ChatLimits.NoticeVersion, 0, [], channel, viewer.Reach.WholeCompany));

        var accepted = viewer.Operation || standing.Accepted;
        var muted = !viewer.Operation && standing.Muted;
        var groups = await queries.GroupsAsync(viewer, cancellationToken);
        var reports = viewer.Moderates ? await queries.WaitingReportsAsync(viewer, cancellationToken) : 0;
        return Result<ChatState>.Success(new ChatState(true, accepted, muted, viewer.Moderates, viewer.Operation, viewer.User, viewer.Name,
            standing.Picture, ChatLimits.NoticeVersion, reports, groups, channel, viewer.Reach.WholeCompany));
    }
}
