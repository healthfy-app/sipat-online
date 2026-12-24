using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Live;

/// <summary>
/// A draw as its screen shows it, the same to everyone at the same moment. <see cref="Now"/> is the server's clock when it
/// answered: each screen counts down to <see cref="ScheduledAt"/> by it, and not by its own clock. Once published,
/// <see cref="RevealAt"/> is the moment every screen starts showing the <see cref="Winners"/>, one after the other, passing
/// by the <see cref="Faces"/>. <see cref="People"/> are the ones in the urn (none while it waits) and <see cref="Mine"/> is
/// who asks, when a participant does.
/// </summary>
public sealed record DrawLive(
    Guid Id,
    Guid SipatEventId,
    string TrainingTitle,
    string? Name,
    DrawStatus Status,
    DrawMode Mode,
    DrawRule Rule,
    DrawChances Chances,
    DateTimeOffset Now,
    int? DayNumber,
    DateTimeOffset? ScheduledAt,
    DateTimeOffset? RevealAt,
    int People,
    string? UrnCode,
    IReadOnlyList<DrawPrizeView> PrizeList,
    IReadOnlyList<DrawWinner> Winners,
    IReadOnlyList<DrawFace> Faces,
    DrawLiveMine? Mine = null);
