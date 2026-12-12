using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>
/// <paramref name="Body"/> is null for a removed message, except for who moderates it. <paramref name="MayModerate"/> and
/// <paramref name="MayMute"/>: what whoever reads may do about it, and about who wrote it.
/// </summary>
public sealed record ChatMessage(long Id, Guid AuthorId, string Author, string? Picture, bool Mine, bool FromOperation, string? Body,
    DateTimeOffset SentAt, bool Removed, bool MayModerate = false, bool MayMute = false);
