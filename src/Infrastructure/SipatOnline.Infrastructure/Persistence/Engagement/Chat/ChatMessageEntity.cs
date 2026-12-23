namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

/// <summary>
/// One text message of a company's chat. A null <see cref="UnitId"/> is the company's general group. A removed
/// message keeps its text until the retention ends, so who moderates can still read what was said.
/// </summary>
public sealed class ChatMessageEntity
{
    public long Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid? UnitId { get; set; }

    public Guid AuthorId { get; set; }

    /// <summary>Written by the operation (shown as "Equipe SIPAT Online"), not by someone of the company.</summary>
    public bool FromOperation { get; set; }

    public string Body { get; set; } = string.Empty;

    public DateTimeOffset SentAt { get; set; }

    public DateTimeOffset? RemovedAt { get; set; }

    public Guid? RemovedBy { get; set; }

    public string? RemovalReason { get; set; }

    /// <summary>Out of the group's sight while the moderation looks at a serious report; it comes back or is removed.</summary>
    public DateTimeOffset? HiddenAt { get; set; }

    /// <summary>Kept past its time as evidence, until the operation says the case is over.</summary>
    public DateTimeOffset? PreservedAt { get; set; }

    public string? PreservedReason { get; set; }
}
