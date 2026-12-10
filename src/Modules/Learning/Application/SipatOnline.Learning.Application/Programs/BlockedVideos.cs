using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// The videos the company of the request cannot use: those that live only in assuntos its plan leaves out, and those
/// made private to other companies. The same rule the days follow, for whoever adds videos another way (the editor).
/// </summary>
public sealed class BlockedVideos(IProgramPlan plan, IProgramQueries queries, IPlatformCourseCatalogStore catalog)
{
    public async Task<IReadOnlySet<Guid>> ListAsync(CancellationToken cancellationToken)
    {
        var hidden = await plan.HiddenSubjectsAsync(cancellationToken);
        var owned = await queries.CompanyCoursesAsync(cancellationToken);
        var models = (await catalog.ListAsync(cancellationToken)).Where(course => !owned.Contains(course.Id)).ToArray();
        var allowed = models
            .Where(course => course.Status == PlatformCourseStatus.Published && course.Videos.Count > 0 && !hidden.Contains(course.Id))
            .SelectMany(course => course.Videos.Select(video => video.Id)).ToHashSet();
        var blocked = models.Where(course => hidden.Contains(course.Id))
            .SelectMany(course => course.Videos.Select(video => video.Id)).Where(id => !allowed.Contains(id)).ToHashSet();
        blocked.UnionWith(await plan.HiddenVideosAsync(cancellationToken));
        return blocked;
    }
}
