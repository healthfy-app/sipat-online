namespace SipatOnline.Engagement.Domain.Help;

/// <summary>What came back to who asked: the last answer, up to which one they read, and the frequent question that came out of it.</summary>
public sealed record HelpAnswers(long LastAnswerId, long RequesterReadId, Guid? ArticleId)
{
    public static HelpAnswers None { get; } = new(0, 0, null);
}
