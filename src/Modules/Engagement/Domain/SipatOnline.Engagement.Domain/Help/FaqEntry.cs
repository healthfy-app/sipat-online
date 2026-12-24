namespace SipatOnline.Engagement.Domain.Help;

/// <summary>A frequent question, written by the operation for every company, shown to who it is for once published.</summary>
public sealed class FaqEntry(Guid id, int position, DateTimeOffset createdAt)
{
    public Guid Id { get; } = id;
    public string Question { get; private set; } = string.Empty;
    public string Answer { get; private set; } = string.Empty;
    public string Subject { get; private set; } = HelpSubjects.Other;
    public HelpAudience Audience { get; private set; }
    public int Position { get; } = position;
    public bool Published { get; private set; }
    public DateTimeOffset CreatedAt { get; } = createdAt;
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid UpdatedBy { get; private set; }

    /// <summary>What it says and who it is for, as the operation wrote it now.</summary>
    public void Write(FaqContent content, Guid by, DateTimeOffset now)
    {
        (Question, Answer, Subject, Audience, Published) = content;
        (UpdatedAt, UpdatedBy) = (now, by);
    }

    /// <summary>One already kept, as it was.</summary>
    public static FaqEntry Kept(Guid id, int position, DateTimeOffset createdAt, FaqContent content, Guid updatedBy, DateTimeOffset updatedAt)
    {
        var entry = new FaqEntry(id, position, createdAt);
        entry.Write(content, updatedBy, updatedAt);
        return entry;
    }

    /// <summary>The audience as the screens name it.</summary>
    public static HelpAudience AudienceOf(string? name) => name switch
    {
        "participants" => HelpAudience.Participants,
        "administration" => HelpAudience.Administration,
        _ => HelpAudience.Everyone
    };

    public static string NameOf(HelpAudience audience) => audience switch
    {
        HelpAudience.Participants => "participants",
        HelpAudience.Administration => "administration",
        _ => "everyone"
    };
}
