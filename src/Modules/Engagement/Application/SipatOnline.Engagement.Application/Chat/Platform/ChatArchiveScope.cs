namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>The messages of a company in a stretch of time: of every group, or of one (the general one when <paramref name="Unit"/> is null).</summary>
public sealed record ChatArchiveScope(Guid CompanyId, DateTimeOffset Since, DateTimeOffset Until, bool AllGroups, Guid? Unit);
