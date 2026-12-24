namespace SipatOnline.Engagement.Domain.Help;

/// <summary>What was asked, as the lists and who answers read it.</summary>
/// <param name="Excerpt">How what was asked begins.</param>
/// <param name="OriginId">The person's request the administration asks for support about; null when it asks on its own.</param>
/// <param name="Page">Where the person was, by its name; null when it says nothing.</param>
/// <param name="Device">What they were using.</param>
public sealed record HelpMatter(string Subject, string Excerpt, long? OriginId, string? Page, string? Device)
{
    /// <summary>What is asked now, in these words.</summary>
    public static HelpMatter Of(string subject, string body, long? originId, string? page, string? device) =>
        new(subject, HelpWords.ExcerptOf(body), originId, page, device);
}
