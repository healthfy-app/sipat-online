using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat.Conversation;

/// <summary>Keeps where the person read up to in a group: only forward.</summary>
public sealed class MarkChatRead(ChatAccess access, IChatPresence presence) : IUseCase<MarkChatReadCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(MarkChatReadCommand command, CancellationToken cancellationToken)
    {
        var found = await access.OpenViewerAsync(cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var place = await access.PlaceAsync(found.Value, command.Group, cancellationToken);
        if (!place.IsSuccess) return place.Error;
        await presence.MarkAsync(found.Value, place.Value, command.LastId, cancellationToken);
        return Done.Success;
    }
}
