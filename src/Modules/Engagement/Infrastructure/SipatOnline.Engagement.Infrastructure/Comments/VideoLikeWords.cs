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

/// <summary>Words about a video, as the operation reads them: a comment under the video or the feedback of a like.</summary>
public sealed record VideoLikeWords(string Author, string Company, string Body, DateTimeOffset SentAt, string? Video = null, int Likes = 0);
