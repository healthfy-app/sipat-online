namespace SipatOnline.Engagement.Application.Help.Faq;

/// <summary>A new question when <paramref name="Id"/> is null; otherwise what one already there says now.</summary>
public sealed record SaveFaqCommand(Guid? Id, HelpArticleDraft Draft);
