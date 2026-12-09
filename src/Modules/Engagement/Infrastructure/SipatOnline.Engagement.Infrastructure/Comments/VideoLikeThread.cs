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

/// <summary>A comment under a video with every answer it got, the oldest answer first.</summary>
public sealed record VideoLikeThread(string Author, string Company, string Body, DateTimeOffset SentAt, IReadOnlyList<VideoLikeWords> Replies, int Likes = 0);
