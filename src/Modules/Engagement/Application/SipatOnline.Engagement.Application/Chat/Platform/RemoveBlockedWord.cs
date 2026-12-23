using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Platform;

public sealed class RemoveBlockedWord(ChatOperation operation, IBlockedWordList words, ChatAudit audit, TimeProvider clock) : IUseCase<RemoveBlockedWordCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveBlockedWordCommand command, CancellationToken cancellationToken)
    {
        var who = operation.Who(ChatErrors.OperationSwitches);
        if (!who.IsSuccess) return who.Error;
        if (!await words.RemoveAsync(command.WordId, cancellationToken)) return Done.Success;
        await audit.OperationAsync(null, "chat.words.removed", "chat-words", "1", clock.GetUtcNow(), cancellationToken);
        await words.SaveAsync(cancellationToken);
        return Done.Success;
    }
}
