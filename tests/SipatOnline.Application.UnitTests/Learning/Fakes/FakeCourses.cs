using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The trainings of the catalog in memory, with what they hold and their pictures; every change goes to the journal.</summary>
internal sealed class FakeCourses(List<string> journal, FakeVideoLibrary library, FakeGrids grids)
    : ICourseReads, ICourseStore, ICourseCoverStore, ICourseTrainingTitles
{
    public Dictionary<Guid, PlatformCourse> Kept { get; } = [];

    public Dictionary<Guid, PlatformCourseCover> Covers { get; } = [];

    /// <summary>The names the companies' trainings took from their contents.</summary>
    public Dictionary<Guid, string> Followed { get; } = [];

    public Task<IReadOnlyList<PlatformCourse>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PlatformCourse>>([.. Kept.Values.OrderBy(course => course.Title, StringComparer.Ordinal)]);

    /// <summary>With the videos it holds now.</summary>
    Task<PlatformCourse?> ICourseReads.FindAsync(Guid courseId, CancellationToken cancellationToken)
    {
        if (!Kept.TryGetValue(courseId, out var course) || !grids.Kept.TryGetValue(courseId, out var grid)
            || grid.Videos.Select(video => video.VideoId).SequenceEqual(course.Videos.Select(video => video.Id))) return Task.FromResult(course);
        var its = course.Videos.ToDictionary(video => video.Id);
        return Task.FromResult<PlatformCourse?>(course with
        {
            Videos = [.. grid.Videos.Select(video => its.GetValueOrDefault(video.VideoId) ?? library.Videos[video.VideoId])]
        });
    }

    public Task<bool> ExistsAsync(Guid courseId, CancellationToken cancellationToken) => Task.FromResult(Kept.ContainsKey(courseId));

    public Task AddAsync(PlatformCourse course, CancellationToken cancellationToken)
    {
        journal.Add("course:add");
        Kept.Add(course.Id, course);
        return Task.CompletedTask;
    }

    public Task<bool> UpdateAsync(Guid courseId, CourseDetails details, CancellationToken cancellationToken) =>
        Change("course:update", courseId, course => course with
        {
            Title = details.Title,
            Description = details.Description,
            Status = details.Status,
            GamificationEnabled = details.GamificationEnabled,
            GameType = details.GameType
        });

    public Task<bool> SetCategoryAsync(Guid courseId, Guid? categoryId, CancellationToken cancellationToken) =>
        Change("course:category", courseId, course => course with { CategoryId = categoryId });

    public Task<bool> SetReadySipatAsync(Guid courseId, bool ready, CancellationToken cancellationToken) =>
        Change("course:ready", courseId, course => course with { IsReadySipat = ready });

    public Task<bool> DeleteAsync(Guid courseId, CancellationToken cancellationToken)
    {
        journal.Add("course:delete");
        return Task.FromResult(Kept.Remove(courseId));
    }

    Task<PlatformCourseCover?> ICourseCoverStore.FindAsync(Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(Covers.GetValueOrDefault(courseId));

    public Task<bool> SetAsync(Guid courseId, PlatformCourseCover cover, DateTimeOffset at, CancellationToken cancellationToken)
    {
        Covers[courseId] = cover;
        return Change("course:cover", courseId, course => course with { CoverContentType = cover.ContentType, CoverUpdatedAt = at });
    }

    public Task<bool> RemoveAsync(Guid courseId, CancellationToken cancellationToken)
    {
        Covers.Remove(courseId);
        return Change("course:no-cover", courseId, course => course with { CoverContentType = null, CoverUpdatedAt = null });
    }

    public Task FollowAsync(Guid courseId, string title, CancellationToken cancellationToken)
    {
        journal.Add("training:title");
        Followed[courseId] = title;
        return Task.CompletedTask;
    }

    private Task<bool> Change(string what, Guid courseId, Func<PlatformCourse, PlatformCourse> change)
    {
        journal.Add(what);
        if (!Kept.TryGetValue(courseId, out var course)) return Task.FromResult(false);
        Kept[courseId] = change(course);
        return Task.FromResult(true);
    }
}
