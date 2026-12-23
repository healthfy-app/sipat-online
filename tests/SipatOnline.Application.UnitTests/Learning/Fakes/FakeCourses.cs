using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The trainings of the catalog in memory, with what they hold and their pictures; every change goes to the journal.</summary>
internal sealed class FakeCourses(List<string> journal, FakeVideoLibrary library)
    : ICourseReads, ICourseStore, ICourseContentStore, ICourseCoverStore, ICourseTrainingTitles
{
    public Dictionary<Guid, PlatformCourse> Kept { get; } = [];

    public Dictionary<Guid, PlatformCourseCover> Covers { get; } = [];

    /// <summary>The names the companies' trainings took from their contents.</summary>
    public Dictionary<Guid, string> Followed { get; } = [];

    /// <summary>The lessons as they were last kept.</summary>
    public IReadOnlyList<CourseLessonDraft> Lessons { get; private set; } = [];

    public Task<IReadOnlyList<PlatformCourse>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PlatformCourse>>([.. Kept.Values.OrderBy(course => course.Title, StringComparer.Ordinal)]);

    Task<PlatformCourse?> ICourseReads.FindAsync(Guid courseId, CancellationToken cancellationToken) => Task.FromResult(Kept.GetValueOrDefault(courseId));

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

    public Task DuplicateAsync(Guid sourceCourseId, PlatformCourse copy, CancellationToken cancellationToken)
    {
        journal.Add("course:duplicate");
        Kept.Add(copy.Id, copy);
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(Guid courseId, CancellationToken cancellationToken)
    {
        journal.Add("course:delete");
        return Task.FromResult(Kept.Remove(courseId));
    }

    public Task<bool> SetStructureAsync(Guid courseId, IReadOnlyList<CourseLessonDraft> lessons, CancellationToken cancellationToken)
    {
        Lessons = lessons;
        return SetVideosAsync(courseId, [.. lessons.SelectMany(lesson => lesson.Videos).Select(video => video.VideoId)], cancellationToken);
    }

    public Task<bool> SetVideosAsync(Guid courseId, IReadOnlyList<Guid> videoIds, CancellationToken cancellationToken)
    {
        if (videoIds.All(library.Videos.ContainsKey))
            return Change("course:videos", courseId, course => course with { Videos = [.. videoIds.Select(id => library.Videos[id])] });
        journal.Add("course:videos");
        return Task.FromResult(false);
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
