namespace SipatOnline.Learning.Application.Distribution;

/// <summary>What the operation reads of one company's learning before it hands the company a training.</summary>
public interface ICompanyLearningReads
{
    /// <summary>The company exists and is active.</summary>
    Task<bool> ActiveAsync(Guid tenantId, CancellationToken token);

    /// <summary>The company's published trainings, by title.</summary>
    Task<IReadOnlyList<DistributionEvent>> PublishedEventsAsync(Guid tenantId, CancellationToken token);

    /// <summary>The courses (days) the company already has, by title.</summary>
    Task<IReadOnlyList<DistributionCourse>> CoursesAsync(Guid tenantId, CancellationToken token);
}
