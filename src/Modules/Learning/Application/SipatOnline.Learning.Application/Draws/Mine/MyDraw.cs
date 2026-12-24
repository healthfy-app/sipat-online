namespace SipatOnline.Learning.Application.Draws.Mine;

/// <summary>
/// A draw of one of the participant's trainings, as they see it: their days, whether they are in the urn and with how
/// many chances, and once published the winners of their urn (their unit's, when drawn by unit) and whether they won. The urn's code and size let anyone check the
/// draw against its record. A draw set ahead adds its <see cref="Name"/>, its day and the moment it is drawn, and its days count
/// only up to its day; a training with no draw yet has one card with no <see cref="DrawId"/>.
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
    string? PrizeName,
    DateTimeOffset? PublishedAt,
    IReadOnlyList<DrawWinner> Winners,
    string? UrnCode,
    int UrnPeople,
    IReadOnlyList<DrawPrizeView> PrizeList,
    Guid? DrawId = null,
    string? Name = null,
    int? DayNumber = null,
    DateTimeOffset? ScheduledAt = null);
