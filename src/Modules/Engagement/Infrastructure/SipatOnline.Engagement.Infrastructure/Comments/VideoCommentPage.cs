using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The comments of a video, the newest first. <paramref name="Available"/> false: the company has them off.</summary>
public sealed record VideoCommentPage(bool Available, bool Muted, bool Moderates, string MyName, string? MyPicture, int Total,
    IReadOnlyList<VideoComment> Items, bool More);
