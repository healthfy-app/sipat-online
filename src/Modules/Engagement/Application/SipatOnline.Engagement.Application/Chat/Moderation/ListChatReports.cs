using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat.Moderation;

/// <summary>The reports of the chat that nobody decided about yet, the oldest first.</summary>
public sealed class ListChatReports(ChatAccess access, IChatQueries queries) : IUseCase<ChatReportsQuery, IReadOnlyList<ChatReport>>
{
    public async Task<Result<IReadOnlyList<ChatReport>>> HandleAsync(ChatReportsQuery query, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        return found.IsSuccess
            ? Result<IReadOnlyList<ChatReport>>.Success(await queries.ReportsAsync(found.Value, cancellationToken))
            : Result<IReadOnlyList<ChatReport>>.Failure(found.Error);
    }
}
