namespace SipatOnline.Engagement.Contracts;

/// <summary>What was written on the like of a video.</summary>
public sealed record SaidOnLike(DateTimeOffset? WrittenAt, string? Body);
