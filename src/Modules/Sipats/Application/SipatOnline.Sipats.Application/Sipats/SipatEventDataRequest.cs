using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <param name="Targets">Who it is for, when it is being created: the groups, none of them being the whole company.</param>
/// <param name="AudienceFrom">Instead of the groups: the same ones of another training (the one it is a copy of).</param>
public sealed record SipatEventDataRequest(
    string? Title,
    string? Description,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    IReadOnlyList<SipatEventTarget>? Targets = null,
    Guid? AudienceFrom = null)
{
    public SipatEventData ToData() => new(Title, Description, StartsAt, EndsAt);
}
