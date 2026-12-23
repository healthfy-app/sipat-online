using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Help;

/// <summary>A frequent question, written by the operation for every company.</summary>
public sealed class HelpArticleEntity
{
    public Guid Id { get; set; }

    public string Question { get; set; } = string.Empty;

    public string Answer { get; set; } = string.Empty;

    public string Subject { get; set; } = HelpSubjects.Other;

    public HelpAudience Audience { get; set; }

    public int Position { get; set; }

    /// <summary>Still being written, it shows only to the operation.</summary>
    public bool Published { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public Guid UpdatedBy { get; set; }
}
