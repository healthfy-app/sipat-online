namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>Section "SipatOnline:BlockedWords".</summary>
public sealed class BlockedWordOptions
{
    public const string SectionName = "SipatOnline:BlockedWords";

    /// <summary>How long the list stays in memory. The instance that changes it reads it again at once; another one, after this.</summary>
    public TimeSpan Kept { get; set; } = TimeSpan.FromSeconds(30);

    public bool IsValid => Kept > TimeSpan.Zero;
}
