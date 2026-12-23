using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>What a day delivers, frozen when it is delivered: its games, where they open, and the games in each video.</summary>
public sealed record LearningContentSnapshot(bool GamificationEnabled, IReadOnlyList<GameModule> Modules,
    IReadOnlyList<CourseModulePlacement> Placements, IReadOnlyList<SnapshotVideo> Videos);
