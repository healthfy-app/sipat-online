namespace SipatOnline.Engagement.Application.Help.Faq;

/// <summary>A frequent question, as the operation writes it. <paramref name="Audience"/>: everyone, participants or administration.</summary>
public sealed record HelpArticleRow(Guid Id, string Question, string Answer, string Subject, string Audience, bool Published, DateTimeOffset UpdatedAt);
