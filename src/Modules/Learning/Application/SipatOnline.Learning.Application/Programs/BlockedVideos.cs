using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// The videos the company of the request cannot use: those that live only in assuntos its plan leaves out, and those
/// made private to other companies. The same rule the days follow, for whoever adds videos another way (the editor).
/// Read once per request and company (the class is scoped): a use case asks more than once.
/// </summary>
public sealed class BlockedVideos(IProgramPlan plan, IProgramQueries queries, ITenantContext tenant)
{
    private (Guid? Company, IReadOnlySet<Guid> Blocked)? read;

    public async Task<IReadOnlySet<Guid>> ListAsync(CancellationToken cancellationToken)
    {
        var company = tenant.CurrentTenantId?.Value;
        if (read is { } kept && kept.Company == company) return kept.Blocked;
        var blocked = await ReadAsync(cancellationToken);
        read = (company, blocked);
        return blocked;
    }

    private async Task<IReadOnlySet<Guid>> ReadAsync(CancellationToken cancellationToken)
    {
        var hidden = await plan.HiddenSubjectsAsync(cancellationToken);
        // the assuntos of the operation: a company's own are kept out of every list of models
        var models = await queries.OperationSubjectsAsync(cancellationToken);
        var allowed = models
            .Where(course => course.Status == PlatformCourseStatus.Published && course.VideoIds.Count > 0 && !hidden.Contains(course.CourseId))
            .SelectMany(course => course.VideoIds).ToHashSet();
        var blocked = models.Where(course => hidden.Contains(course.CourseId))
            .SelectMany(course => course.VideoIds).Where(id => !allowed.Contains(id)).ToHashSet();
        blocked.UnionWith(await plan.HiddenVideosAsync(cancellationToken));
        return blocked;
    }
}
