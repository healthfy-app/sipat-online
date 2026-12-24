namespace SipatOnline.Engagement.Domain.Help;

/// <summary>What a frequent question says, who it is for, and whether they already see it.</summary>
public sealed record FaqContent(string Question, string Answer, string Subject, HelpAudience Audience, bool Published);
