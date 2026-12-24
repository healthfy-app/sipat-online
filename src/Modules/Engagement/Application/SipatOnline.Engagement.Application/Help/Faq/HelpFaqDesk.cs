using SipatOnline.Engagement.Application.Help.Requests;

namespace SipatOnline.Engagement.Application.Help.Faq;

/// <summary>Every frequent question, published or not, and what was asked the most in the last <paramref name="Days"/> days.</summary>
public sealed record HelpFaqDesk(IReadOnlyList<HelpArticleRow> Items, IReadOnlyList<HelpDemand> Demand, int Days);
