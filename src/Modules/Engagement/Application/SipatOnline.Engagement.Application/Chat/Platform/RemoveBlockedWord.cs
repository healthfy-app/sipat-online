using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>Lets a word be written again, in the chat and in the comments.</summary>
public sealed class RemoveBlockedWord(ChatOperation operation, IBlockedWordList words, AuditedChange changes, AuditLines lines)
    : IUseCase<RemoveBlockedWordCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveBlockedWordCommand command, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationSwitches);
        if (!who.IsSuccess) return who.Error;
        return await changes.KeepAsync(
            async token => ChangeTrace.When(await words.RemoveAsync(command.WordId, token), lines.OnWords(ChatAuditActions.WordsRemoved, 1)),
            cancellationToken);
    }
}
