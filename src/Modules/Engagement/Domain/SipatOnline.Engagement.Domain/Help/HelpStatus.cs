namespace SipatOnline.Engagement.Domain.Help;

/// <summary>Whose turn it is in a request.</summary>
public enum HelpStatus
{
    /// <summary>Of who answers.</summary>
    Waiting = 0,

    /// <summary>Of who asked.</summary>
    Answered = 1,

    Closed = 2
}
