using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>A draw for who runs it: its rules, the urn's size, each round, and the round of the moment (null: all done);
/// the urn's code and whether the urn still gives it. A draw set ahead adds its name, its day (by id, position from 1,
/// name and date), its hour ("HH:mm") and the moment it is drawn; <see cref="UnitIds"/> let it be edited.</summary>
public sealed record DrawView(
    Guid Id,
    Guid SipatEventId,
    string TrainingTitle,
    DrawMode Mode,
    DrawRule Rule,
    DrawChances Chances,
    int Prizes,
    DrawStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? PublishedAt,
    IReadOnlyList<string> UnitNames,
    int People,
    int ChancesTotal,
    int? CurrentRound,
    IReadOnlyList<DrawRoundView> Rounds,
    IReadOnlyList<DrawPrizeView> PrizeList,
    string UrnCode,
    bool UrnIntact,
    IReadOnlyList<Guid> UnitIds,
    string? Name = null,
    DrawDay? Day = null,
    string? Time = null,
    DateTimeOffset? ScheduledAt = null);
