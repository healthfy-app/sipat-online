namespace SipatOnline.Sipats.Endpoints.SipatEvents;

public sealed record SipatEventResponse(
    Guid Id,
    Guid TenantId,
    string Title,
    string? Description,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status,
    DateTimeOffset CreatedAt);
