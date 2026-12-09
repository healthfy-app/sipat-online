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

/// <summary>A comment (or an answer, <paramref name="Answer"/>) among the most liked, with the video it is under.</summary>
public sealed record VideoLikeTopComment(string Author, string Company, string Body, DateTimeOffset SentAt, int Likes, bool Answer, string Video,
    string? Picture, string? Frame);
