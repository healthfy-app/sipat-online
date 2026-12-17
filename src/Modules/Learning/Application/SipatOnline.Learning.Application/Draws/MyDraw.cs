namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// The draw of one of the participant's trainings, as they see it: their days, whether they are in the urn and with how
/// many chances, and once published the winners of their urn (their unit's, when drawn by unit) and whether they won.
/// </summary>
public sealed record MyDraw(
    Guid SipatEventId,
    string Title,
    DateTimeOffset EndsAt,
    int DaysDone,
    int DaysTotal,
    MyDrawStage Stage,
    bool InUrn,
    int Chances,
    string? UnitName,
    bool Won,
    int? Prize,
    DateTimeOffset? PublishedAt,
    IReadOnlyList<DrawWinner> Winners);
