using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>Blocks the words given (one or many); the ones already blocked are left as they are. Gives the ones that entered.</summary>
public sealed class AddBlockedWords(ChatOperation operation, IBlockedWordList words, AuditedChange changes, AuditLines lines, TimeProvider clock)
    : IUseCase<AddBlockedWordsCommand, IReadOnlyList<ChatBlockedWord>>
{
    public async Task<Result<IReadOnlyList<ChatBlockedWord>>> HandleAsync(AddBlockedWordsCommand command, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationSwitches);
        if (!who.IsSuccess) return who.Error;
        var wanted = ChatWords.Blocked(command.Words);
        if (wanted.Count == 0) return ChatErrors.WordInvalid;
        if (await words.CountAsync(cancellationToken) + wanted.Count > ChatLimits.MaximumWords) return ChatErrors.TooManyWords;

        return await changes.RunAsync(
            async token => Result<IReadOnlyList<ChatBlockedWord>>.Success(await words.AddAsync(wanted, who.Value, clock.GetUtcNow(), token)),
            added => added.Count == 0 ? [] : [lines.OnWords(ChatAuditActions.WordsAdded, added.Count)],
            cancellationToken);
    }
}
