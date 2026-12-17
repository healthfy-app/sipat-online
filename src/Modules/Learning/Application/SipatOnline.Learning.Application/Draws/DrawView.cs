namespace SipatOnline.Learning.Application.Draws;

/// <summary>A draw for who runs it: its rules, the urn's size, each round, and the round of the moment (null: all done).</summary>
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
    IReadOnlyList<DrawRoundView> Rounds);
