namespace SipatOnline.Engagement.Endpoints.Help;

/// <summary>The frequent questions in their new order.</summary>
public sealed record HelpOrder(IReadOnlyList<Guid>? Ids);
