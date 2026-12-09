using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>A video many watched and few liked: worth a look.</summary>
public sealed record VideoLikeAttention(string Reference, string Title, string? Picture, string? Frame, int Viewers, int Likes, int Rate);
