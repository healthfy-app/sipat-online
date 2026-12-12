using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Conversation;

/// <summary>Writes in a group.</summary>
public sealed class SendChatMessage(ChatAccess access, ChatWriting writing, ChatPosting posting) : IUseCase<SendChatMessageCommand, ChatMessage>
{
    public async Task<Result<ChatMessage>> HandleAsync(SendChatMessageCommand command, CancellationToken cancellationToken)
    {
        var found = await access.OpenViewerAsync(cancellationToken);
        if (!found.IsSuccess) return Result<ChatMessage>.Failure(found.Error);
        var viewer = found.Value;
        var place = await access.PlaceAsync(viewer, command.Group, cancellationToken);
        if (!place.IsSuccess) return Result<ChatMessage>.Failure(place.Error);
        var body = await writing.CheckAsync(viewer, command.Text, cancellationToken);
        return body.IsSuccess
            ? Result<ChatMessage>.Success(await posting.PostAsync(viewer, place.Value, body.Value, cancellationToken))
            : Result<ChatMessage>.Failure(body.Error);
    }
}
