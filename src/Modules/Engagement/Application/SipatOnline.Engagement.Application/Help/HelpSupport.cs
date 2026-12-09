namespace SipatOnline.Engagement.Application.Help;

/// <summary>What the company asked the operation, with the questions that may already answer it.</summary>
public sealed record HelpSupport(bool Operation, IReadOnlyList<HelpArticle> Faq, IReadOnlyList<HelpRow> Items, bool More);
