namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>The words the operation blocks in the chat and the comments. Changes wait for <see cref="SaveAsync"/>.</summary>
public interface IBlockedWordList
{
    Task<IReadOnlyList<ChatBlockedWord>> ListAsync(CancellationToken cancellationToken);

    /// <summary>The keys of the words already blocked.</summary>
    Task<IReadOnlySet<string>> KeysAsync(CancellationToken cancellationToken);

    ChatBlockedWord Add(string word, string key, Guid by, DateTimeOffset now);

    /// <summary>Takes a word out. False when there was none.</summary>
    Task<bool> RemoveAsync(Guid wordId, CancellationToken cancellationToken);

    /// <summary>Saves, and makes the chat and the comments read the list again.</summary>
    Task SaveAsync(CancellationToken cancellationToken);
}
