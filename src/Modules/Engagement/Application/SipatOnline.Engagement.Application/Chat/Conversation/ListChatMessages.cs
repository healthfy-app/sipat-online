using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Application.Paces;

namespace SipatOnline.Engagement.Application.Chat.Conversation;

/// <summary>The messages of a group. Who comes from outside into a company's group is a visit, written down once in a while.</summary>
public sealed class ListChatMessages(ChatAccess access, IChatQueries queries, IVisits visits, ChatOptions options, AuditedChange changes, AuditLines lines)
    : IUseCase<ChatMessagesQuery, ChatPage>
{
    public async Task<Result<ChatPage>> HandleAsync(ChatMessagesQuery query, CancellationToken cancellationToken)
    {
        var found = await access.OpenViewerAsync(cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var viewer = found.Value;
        var place = await access.PlaceAsync(viewer, query.Group, cancellationToken);
        if (!place.IsSuccess) return place.Error;

        if (viewer.Outside && query.After is null && query.Before is null &&
            visits.IsFirst($"chat:{viewer.User:N}:{viewer.Tenant:N}:{place.Value.Unit:N}", options.VisitKept))
            await changes.NoteAsync(lines.OnGroup(ChatAuditActions.GroupOpenedByOperation, place.Value), cancellationToken);
        return Result<ChatPage>.Success(await queries.PageAsync(viewer, place.Value, query.After, query.Before, cancellationToken));
    }
}
