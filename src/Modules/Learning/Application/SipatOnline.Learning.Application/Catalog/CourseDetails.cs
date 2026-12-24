using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>What the operation writes of a training, besides what it holds.</summary>
public sealed record CourseDetails(
    string Title, string? Description, PlatformCourseStatus Status, bool GamificationEnabled, GamificationGameType GameType)
{
    /// <summary>What the training has now.</summary>
    public static CourseDetails Of(PlatformCourse course) =>
        new(course.Title, course.Description, course.Status, course.GamificationEnabled, course.GameType);
}
