namespace SipatOnline.Engagement.Application.Help.Faq;

/// <summary>The ones given come first, in this order; the others follow as they were.</summary>
public sealed record OrderFaqCommand(IReadOnlyList<Guid>? Ids);
