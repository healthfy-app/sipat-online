using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat;

public sealed record ChatReport(Guid Id, long MessageId, string Group, string Author, Guid AuthorId, string Body, string Category, string? Reason,
    DateTimeOffset CreatedAt, bool Removed, bool Hidden, bool Mine, bool MayMute);
