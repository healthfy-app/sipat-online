namespace SipatOnline.Engagement.Domain.Help;

/// <summary>Whose turn it is in a request and since when: what every message, and closing it, changes.</summary>
public sealed record HelpTurn(HelpStatus Status, DateTimeOffset OpenedAt, DateTimeOffset LastMessageAt, DateTimeOffset? WaitingSince,
    DateTimeOffset? FirstAnsweredAt, DateTimeOffset? ClosedAt, Guid? ClosedBy)
{
    /// <summary>Asked now, it waits for who answers.</summary>
    public static HelpTurn Opened(DateTimeOffset now) => new(HelpStatus.Waiting, now, now, now, null, null, null);
}
