namespace SipatOnline.Engagement.Application.Help;

/// <summary>A frequent question, as who it is for reads it.</summary>
public sealed record HelpArticle(Guid Id, string Question, string Answer, string Subject);
