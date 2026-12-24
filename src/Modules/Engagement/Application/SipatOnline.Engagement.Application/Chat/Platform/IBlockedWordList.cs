namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>The words the operation blocks in the chat and the comments. Both read the list again once a change is kept.</summary>
public interface IBlockedWordList
{
    Task<IReadOnlyList<ChatBlockedWord>> ListAsync(CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    /// <summary>Blocks these words, each with its key. Gives the ones that entered: one already blocked, even at this very moment, stays as it was.</summary>
    Task<IReadOnlyList<ChatBlockedWord>> AddAsync(IReadOnlyList<(string Word, string Key)> words, Guid by, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Takes a word out. False when there was none.</summary>
    Task<bool> RemoveAsync(Guid wordId, CancellationToken cancellationToken);
}
