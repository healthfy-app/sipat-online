using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>
/// <paramref name="Body"/> is null for a removed message, except for who moderates it. <paramref name="MayModerate"/> and
/// <paramref name="MayMute"/>: what whoever reads may do about it, and about who wrote it.
/// </summary>
public sealed record ChatMessage(long Id, Guid AuthorId, string Author, string? Picture, bool Mine, bool FromOperation, string? Body,
    DateTimeOffset SentAt, bool Removed, bool MayModerate = false, bool MayMute = false);
