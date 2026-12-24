using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Domain.Catalog;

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

    /// <summary>Whether this video is one of <see cref="ListAsync"/>: for whoever asks of one alone, without reading the whole library.</summary>
    public async Task<bool> IsBlockedAsync(Guid videoId, CancellationToken cancellationToken)
    {
        if (read is { } kept && kept.Company == tenant.CurrentTenantId?.Value) return kept.Blocked.Contains(videoId);
        return await plan.HidesVideoAsync(videoId, cancellationToken)
            || LeftOut(await queries.OperationSubjectsWithAsync(videoId, cancellationToken), await plan.HiddenSubjectsAsync(cancellationToken)).Contains(videoId);
    }

    private async Task<IReadOnlySet<Guid>> ReadAsync(CancellationToken cancellationToken)
    {
        var blocked = LeftOut(await queries.OperationSubjectsAsync(cancellationToken), await plan.HiddenSubjectsAsync(cancellationToken));
        blocked.UnionWith(await plan.HiddenVideosAsync(cancellationToken));
        return blocked;
    }

    /// <summary>The videos that live only in assuntos the plan leaves out.</summary>
    /// <param name="models">The assuntos of the operation: a company's own are kept out of every list of models.</param>
    /// <param name="hidden">The ones the plan leaves out.</param>
    private static HashSet<Guid> LeftOut(IReadOnlyList<SubjectVideos> models, IReadOnlySet<Guid> hidden)
    {
        var allowed = models
            .Where(course => course.Status == PlatformCourseStatus.Published && course.VideoIds.Count > 0 && !hidden.Contains(course.CourseId))
            .SelectMany(course => course.VideoIds).ToHashSet();
        return models.Where(course => hidden.Contains(course.CourseId))
            .SelectMany(course => course.VideoIds).Where(id => !allowed.Contains(id)).ToHashSet();
    }
}
