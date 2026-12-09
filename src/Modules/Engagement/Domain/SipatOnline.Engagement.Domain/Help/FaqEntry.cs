namespace SipatOnline.Engagement.Domain.Help;

/// <summary>A frequent question, written by the operation for every company, shown to who it is for once published.</summary>
public sealed class FaqEntry(Guid id, int position, DateTimeOffset createdAt)
{
    public Guid Id { get; } = id;
    public string Question { get; private set; } = string.Empty;
    public string Answer { get; private set; } = string.Empty;
    public string Subject { get; private set; } = HelpSubjects.Other;
    public HelpAudience Audience { get; private set; }
    public int Position { get; private set; } = position;
    public bool Published { get; private set; }
    public DateTimeOffset CreatedAt { get; } = createdAt;
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid UpdatedBy { get; private set; }

    /// <summary>What it says and who it is for, as the operation wrote it now.</summary>
    public void Write(string question, string answer, string subject, HelpAudience audience, bool published, Guid by, DateTimeOffset now)
    {
        (Question, Answer, Subject, Audience, Published) = (question, answer, subject, audience, published);
        (UpdatedAt, UpdatedBy) = (now, by);
    }

    public void MoveTo(int position) => Position = position;

    /// <summary>One already kept, as it was.</summary>
    public static FaqEntry Kept(Guid id, string question, string answer, string subject, HelpAudience audience, int position, bool published,
        DateTimeOffset createdAt, DateTimeOffset updatedAt, Guid updatedBy)
    {
        var entry = new FaqEntry(id, position, createdAt);
        entry.Write(question, answer, subject, audience, published, updatedBy, updatedAt);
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
