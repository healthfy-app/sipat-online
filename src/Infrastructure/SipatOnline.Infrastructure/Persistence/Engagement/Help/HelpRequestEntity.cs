using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Help;

/// <summary>
/// Someone asked for help, and the conversation that came of it. There are two kinds, told apart by
/// <see cref="ToOperation"/>: a person asks the administration of their own company, and the administration asks the
/// operation for support. The second may be about one of the first (<see cref="OriginId"/>), and is another request.
/// </summary>
public sealed class HelpRequestEntity
{
    public long Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid RequesterId { get; set; }

    /// <summary>The administration of the company asks the operation. It is the company's: anyone who administers it goes on with it.</summary>
    public bool ToOperation { get; set; }

    /// <summary>The person's request the administration asked for support about; null when it asked on its own.</summary>
    public long? OriginId { get; set; }

    /// <summary>What it is about (see <see cref="HelpSubjects"/>).</summary>
    public string Subject { get; set; } = HelpSubjects.Other;

    /// <summary>The beginning of what was asked, for the lists.</summary>
    public string Excerpt { get; set; } = string.Empty;

    public HelpStatus Status { get; set; }

    public DateTimeOffset OpenedAt { get; set; }

    public DateTimeOffset LastMessageAt { get; set; }

    /// <summary>Since when it waits for who answers; null while it does not.</summary>
    public DateTimeOffset? WaitingSince { get; set; }

    public DateTimeOffset? FirstAnsweredAt { get; set; }

    public DateTimeOffset? ClosedAt { get; set; }

    public Guid? ClosedBy { get; set; }

    /// <summary>The last answer. Past <see cref="RequesterReadId"/>, there is something new for who asked.</summary>
    public long LastAnswerId { get; set; }

    public long RequesterReadId { get; set; }

    /// <summary>Where the person was when they asked, by its name; null when it says nothing.</summary>
    public string? Page { get; set; }

    /// <summary>What they were using: browser, system, size of the screen, version.</summary>
    public string? Device { get; set; }

    /// <summary>The frequent question that came out of it.</summary>
    public Guid? ArticleId { get; set; }
}
