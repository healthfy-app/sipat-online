using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>The times the chat keeps to (section <c>Chat</c>).</summary>
public sealed class ChatOptions
{
    public const string SectionName = "Chat";

    /// <summary>How long a message taken away is still told to who is reading, so it leaves their screen.</summary>
    public TimeSpan RemovedShownFor { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>The operation inside a company's group is a visit: written down once in this time, per group.</summary>
    public TimeSpan VisitKept { get; set; } = TimeSpan.FromHours(1);

    /// <summary>How long what is said in the chat, and under the videos, is kept: a promise of the texts, not a setting (<see cref="ChatLimits.KeptDays"/>).</summary>
    public TimeSpan Kept { get; } = TimeSpan.FromDays(ChatLimits.KeptDays);

    public bool IsValid => RemovedShownFor > TimeSpan.Zero && VisitKept > TimeSpan.Zero;
}
