using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>The words the operation blocks in the chat and in the comments.</summary>
public sealed class ListBlockedWords(ChatOperation operation, IBlockedWordList words) : IUseCase<BlockedWordsQuery, IReadOnlyList<ChatBlockedWord>>
{
    public async Task<Result<IReadOnlyList<ChatBlockedWord>>> HandleAsync(BlockedWordsQuery query, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationSwitches);
        return who.IsSuccess
            ? Result<IReadOnlyList<ChatBlockedWord>>.Success(await words.ListAsync(cancellationToken))
            : Result<IReadOnlyList<ChatBlockedWord>>.Failure(who.Error);
    }
}
