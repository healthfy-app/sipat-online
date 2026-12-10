using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>Who is at the comments: in which company, and what they are there.</summary>
/// <param name="Moderates">Moderates under every video: the administration and the operation. A coordinator moderates in their own place, what is of their units' people.</param>
/// <param name="Reach">How far they reach in the moderation.</param>
public sealed record CommentViewer(Guid Tenant, Guid User, string Name, string? Picture, bool Operation, bool Moderates, bool Muted, bool Enabled, CompanyReach Reach);
