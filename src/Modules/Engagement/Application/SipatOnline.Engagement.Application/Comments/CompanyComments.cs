namespace SipatOnline.Engagement.Application.Comments;

/// <summary>The comments of one company in numbers: how many there are, and what waits for its moderation.</summary>
/// <param name="Enabled">The participants read and write: the plan has the comments, and they are not turned off.</param>
public sealed record CompanyComments(Guid Id, string Name, bool IsActive, bool Enabled, int Comments, int Questions, int Reported, DateTimeOffset? LastAt);
