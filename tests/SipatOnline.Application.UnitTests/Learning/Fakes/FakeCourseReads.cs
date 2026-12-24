using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

internal sealed class FakeCourseReads(params PlatformCourse[] courses) : ICourseReads
{
    public Task<IReadOnlyList<PlatformCourse>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<PlatformCourse>>(courses);

    public Task<PlatformCourse?> FindAsync(Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(courses.SingleOrDefault(course => course.Id == courseId));

    public Task<bool> ExistsAsync(Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(courses.Any(course => course.Id == courseId));
}
