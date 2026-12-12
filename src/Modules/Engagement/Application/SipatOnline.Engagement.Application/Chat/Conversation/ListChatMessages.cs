using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Conversation;

/// <summary>The messages of a group. The operation inside a company's group is a visit, written down once in a while.</summary>
public sealed class ListChatMessages(ChatAccess access, IChatPace pace, IChatPosts posts, IChatQueries queries, ChatAudit audit)
    : IUseCase<ChatMessagesQuery, ChatPage>
{
    public async Task<Result<ChatPage>> HandleAsync(ChatMessagesQuery query, CancellationToken cancellationToken)
    {
        var found = await access.OpenViewerAsync(cancellationToken);
        if (!found.IsSuccess) return Result<ChatPage>.Failure(found.Error);
        var viewer = found.Value;
        var place = await access.PlaceAsync(viewer, query.Group, cancellationToken);
        if (!place.IsSuccess) return Result<ChatPage>.Failure(place.Error);

        if (viewer.Operation && query.After is null && query.Before is null && pace.FirstVisit(viewer, place.Value))
        {
            await audit.WriteAsync(viewer, "chat.group.opened_by_operation", "chat-group", ChatGroups.Key(place.Value.Unit), cancellationToken);
            await posts.SaveAsync(cancellationToken);
        }

        return Result<ChatPage>.Success(await queries.PageAsync(viewer, place.Value, query.After, query.Before, cancellationToken));
    }
}
