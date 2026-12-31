namespace SipatOnline.Learning.Application.Catalog;

/// <summary>Where the operation finds a training of its catalog.</summary>
public static class CourseAddresses
{
    /// <summary>The address changes with the picture, so the browser can keep it.</summary>
    public static string Cover(Guid courseId, DateTimeOffset? changedAt) =>
        $"/api/platform/catalog/courses/{courseId:D}/cover?v={changedAt?.ToUnixTimeMilliseconds() ?? 0}";
}
