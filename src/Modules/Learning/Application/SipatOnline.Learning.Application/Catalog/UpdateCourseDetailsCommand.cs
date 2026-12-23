using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The name, description, status and game setting of a training's content.</summary>
/// <param name="Status">None when what was asked for is not a status there is.</param>
/// <param name="GameType">The name of the kind of game; none keeps the one it has.</param>
public sealed record UpdateCourseDetailsCommand(
    Guid CourseId,
    string? Title,
    string? Description,
    PlatformCourseStatus? Status,
    bool GamificationEnabled,
    string? GameType = null);
