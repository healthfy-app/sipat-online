namespace SipatOnline.Engagement.Application.Help;

/// <param name="SourceRequestId">The request it came from, when it did.</param>
public sealed record HelpArticleDraft(string? Question, string? Answer, string? Subject, string? Audience, bool Published, long? SourceRequestId = null);
