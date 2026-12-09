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

/// <summary>How the author of a comment shows.</summary>
public sealed record CommentAuthor(string Name, string? Picture, Guid? UnitId);
