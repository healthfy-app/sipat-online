using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Conversation;

public sealed class MarkChatRead(ChatAccess access, IChatPresence presence) : IUseCase<MarkChatReadCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(MarkChatReadCommand command, CancellationToken cancellationToken)
    {
        var found = await access.OpenViewerAsync(cancellationToken);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var place = await access.PlaceAsync(found.Value, command.Group, cancellationToken);
        if (!place.IsSuccess) return Result<bool>.Failure(place.Error);
        await presence.MarkAsync(found.Value, place.Value, command.LastId, cancellationToken);
        return Result<bool>.Success(true);
    }
}
