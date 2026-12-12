using System.Globalization;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>Blocks the words given (one or many); the ones already blocked are left as they are. Gives the ones that entered.</summary>
public sealed class AddBlockedWords(ChatOperation operation, IBlockedWordList words, ChatAudit audit, TimeProvider clock)
    : IUseCase<AddBlockedWordsCommand, IReadOnlyList<ChatBlockedWord>>
{
    public async Task<Result<IReadOnlyList<ChatBlockedWord>>> HandleAsync(AddBlockedWordsCommand command, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationSwitches);
        if (!who.IsSuccess) return Result<IReadOnlyList<ChatBlockedWord>>.Failure(who.Error);
        var wanted = ChatWords.Blocked(command.Words);
        if (wanted.Count == 0) return Result<IReadOnlyList<ChatBlockedWord>>.Failure(ChatErrors.WordInvalid);
        var known = await words.KeysAsync(cancellationToken);
        if (known.Count + wanted.Count > ChatLimits.MaximumWords) return Result<IReadOnlyList<ChatBlockedWord>>.Failure(ChatErrors.TooManyWords);

        var now = clock.GetUtcNow();
        var added = wanted.Where(item => !known.Contains(item.Key)).Select(item => words.Add(item.Word, item.Key, who.Value, now)).ToArray();
        if (added.Length > 0)
        {
            await audit.OperationAsync(null, "chat.words.added", "chat-words", added.Length.ToString(CultureInfo.InvariantCulture), now, cancellationToken);
            await words.SaveAsync(cancellationToken);
        }

        return Result<IReadOnlyList<ChatBlockedWord>>.Success(added);
    }
}
