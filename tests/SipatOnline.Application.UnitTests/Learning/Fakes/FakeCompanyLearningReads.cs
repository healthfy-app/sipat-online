using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>One active company, with nothing published.</summary>
internal sealed class FakeCompanyLearningReads(Guid active) : ICompanyLearningReads
{
    public Task<bool> ActiveAsync(Guid tenantId, CancellationToken token) => Task.FromResult(tenantId == active);

    public Task<IReadOnlyList<DistributionEvent>> PublishedEventsAsync(Guid tenantId, CancellationToken token) =>
        Task.FromResult<IReadOnlyList<DistributionEvent>>([]);

    public Task<IReadOnlyList<DistributionCourse>> CoursesAsync(Guid tenantId, CancellationToken token) =>
        Task.FromResult<IReadOnlyList<DistributionCourse>>([]);
}
