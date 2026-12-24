using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat.Moderation;

/// <summary>Who is silenced in the chat, and why.</summary>
public sealed class ListChatMuted(ChatAccess access, IChatQueries queries) : IUseCase<ChatMutedQuery, IReadOnlyList<ChatMuted>>
{
    public async Task<Result<IReadOnlyList<ChatMuted>>> HandleAsync(ChatMutedQuery query, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        return found.IsSuccess
            ? Result<IReadOnlyList<ChatMuted>>.Success(await queries.MutedAsync(found.Value, cancellationToken))
            : Result<IReadOnlyList<ChatMuted>>.Failure(found.Error);
    }
}
