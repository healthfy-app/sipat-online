namespace SipatOnline.Engagement.Domain.Text;

/// <summary>Why the guard refuses a text. How it is said is of who refuses: the chat, the comments, the feedback of a like.</summary>
public enum TextRefusal
{
    /// <summary>More lines than <see cref="TextGuard.MaximumLines"/>.</summary>
    TooManyLines,

    /// <summary>More emojis than <see cref="TextGuard.MaximumSymbols"/>.</summary>
    TooManySymbols,

    /// <summary>A link or an e-mail.</summary>
    Address
}
