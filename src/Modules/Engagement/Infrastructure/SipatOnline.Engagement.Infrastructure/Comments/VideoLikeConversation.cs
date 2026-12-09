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

/// <summary>Everything said about one video: every feedback of its likes and every comment under it, with the conversations.</summary>
public sealed record VideoLikeConversation(IReadOnlyList<VideoLikeWords> Feedback, IReadOnlyList<VideoLikeThread> Comments);
