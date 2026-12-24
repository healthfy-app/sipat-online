using SipatOnline.Engagement.Application.Help.Faq;
using SipatOnline.Engagement.Application.Help.Lists;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>A person's own page of help: the questions that may already answer them, and what they asked.</summary>
public sealed record HelpHome(IReadOnlyList<HelpArticle> Faq, IReadOnlyList<HelpRow> Requests);
