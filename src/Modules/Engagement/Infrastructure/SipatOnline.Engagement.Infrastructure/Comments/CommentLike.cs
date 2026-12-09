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

/// <summary>The like of a comment after a tap: whether the person likes it now and how many do.</summary>
public sealed record CommentLike(bool Liked, int Likes);
