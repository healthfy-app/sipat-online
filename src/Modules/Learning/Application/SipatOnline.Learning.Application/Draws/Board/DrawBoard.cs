using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Board;

/// <summary>
/// A draw with what its screen shows that is the same whoever looks: the name of its training, its day and its moment, the
/// names of the units when it is by unit and, once published, each winner with the unit of the round won (null: the one urn)
/// and the faces that pass by, for the whole draw and for the urn of each unit. Read once and kept for a moment (see
/// <see cref="IShortMemory"/>).
/// </summary>
public sealed record DrawBoard(
    PrizeDraw Draw,
    string TrainingTitle,
    int? DayNumber,
    DateTimeOffset? ScheduledAt,
    IReadOnlyDictionary<Guid, string> UnitNames,
    IReadOnlyList<(Guid? UnitId, DrawWinner Winner)> Winners,
    IReadOnlyList<DrawFace> Faces,
    IReadOnlyDictionary<Guid, IReadOnlyList<DrawFace>> UnitFaces);
