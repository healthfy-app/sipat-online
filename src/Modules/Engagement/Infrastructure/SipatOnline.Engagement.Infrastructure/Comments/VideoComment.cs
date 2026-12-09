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

/// <summary>
/// A comment as a participant sees it, with its first answers and how many there are, how many liked it and whether
/// the person did.
/// </summary>
public sealed record VideoComment(long Id, string Author, string? Picture, bool Mine, bool FromOperation, bool FromCompany, string Body,
    DateTimeOffset SentAt, int ReplyCount, IReadOnlyList<VideoComment> Replies, int Likes = 0, bool Liked = false);
