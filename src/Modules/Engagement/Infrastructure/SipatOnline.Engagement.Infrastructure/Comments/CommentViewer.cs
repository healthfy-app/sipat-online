using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Profile;
using SipatOnline.Learning.Application;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>Who is at the comments: in which company, and what they are there.</summary>
/// <param name="Moderates">Moderates under every video: the administration and the operation. A coordinator moderates in their own place, what is of their units' people.</param>
/// <param name="Reach">How far they reach in the moderation.</param>
public sealed record CommentViewer(Guid Tenant, Guid User, string Name, string? Picture, bool Operation, bool Moderates, bool Muted, bool Enabled, CompanyReach Reach);
