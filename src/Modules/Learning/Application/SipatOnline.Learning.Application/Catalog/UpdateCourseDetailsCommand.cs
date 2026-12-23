using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The name, description, status and game setting of a training's content, as the catalog service takes them.</summary>
public sealed record UpdateCourseDetailsCommand(
    Guid CourseId,
    string? Title,
    string? Description,
    PlatformCourseStatus Status,
    bool GamificationEnabled,
    GamificationGameType? GameType);
