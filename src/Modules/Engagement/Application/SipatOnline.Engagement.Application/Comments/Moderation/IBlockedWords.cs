namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>The words the operation blocks.</summary>
public interface IBlockedWords
{
    /// <summary>The blocked word found in the text, or null.</summary>
    Task<string?> FindAsync(string text, CancellationToken cancellationToken);
}
