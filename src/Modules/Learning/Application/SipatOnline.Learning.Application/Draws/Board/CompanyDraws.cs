using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Board;

/// <summary>
/// What every participant's list of draws has in common, read once for the whole company: its published trainings, its
/// draws that were not cancelled (without their urns), the days of the trainings with draws set ahead, the winners of
/// each published draw with the unit of their round and, when a draw is by unit, the names of the units.
/// </summary>
public sealed record CompanyDraws(
    IReadOnlyList<DrawTraining> Trainings,
    IReadOnlyList<DrawOutline> Draws,
    IReadOnlyDictionary<Guid, IReadOnlyDictionary<Guid, DrawDay>> Days,
    IReadOnlyDictionary<Guid, IReadOnlyList<(Guid? UnitId, DrawWinner Winner)>> Winners,
    IReadOnlyDictionary<Guid, string> UnitNames);
