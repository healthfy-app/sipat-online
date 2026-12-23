using System.Text.RegularExpressions;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// The trainings of the operation the company can take ready: the ones marked as a ready SIPAT or, while none is
/// marked, every one published that its plan can use.
/// </summary>
public sealed partial class ReadyCatalog(
    ProgramAccess access,
    IProgramPlan plan,
    BlockedVideos blockedVideos,
    IPlatformCourseCatalogStore catalog,
    IProgramDays programDays)
{
    public async Task<Result<IReadOnlyList<ReadyTraining>>> ListAsync(CancellationToken cancellationToken)
    {
        var company = access.Company();
        if (!company.IsSuccess) return Result<IReadOnlyList<ReadyTraining>>.Failure(company.Error);
        var (courses, blocked) = await OfferedAsync(cancellationToken);
        return Result<IReadOnlyList<ReadyTraining>>.Success(courses.Select(course =>
        {
            var days = AsTaken(course, TitlesOf(course), blocked);
            var videos = days.SelectMany(day => day.VideoIds).ToHashSet();
            return new ReadyTraining(course.Id, course.Title, course.CoverContentType is null ? null : course.CoverUpdatedAt?.ToUnixTimeMilliseconds() ?? 0,
                days, videos.Count, course.Videos.Where(video => videos.Contains(video.Id)).Sum(video => Math.Max(0, video.DurationMilliseconds)), course.OpensByDay);
        }).ToArray());
    }

    /// <summary>A ready training with its days dated in a row from the first one. Nothing is written.</summary>
    public async Task<Result<ReadyTraining>> DatedAsync(Guid courseId, DateOnly startsOn, bool weekdaysOnly, CancellationToken cancellationToken)
    {
        var offered = await ListAsync(cancellationToken);
        if (!offered.IsSuccess) return Result<ReadyTraining>.Failure(offered.Error);
        if (offered.Value.FirstOrDefault(item => item.CourseId == courseId) is not { } ready
            || await catalog.FindCourseAsync(courseId, cancellationToken) is not { } course)
            return Result<ReadyTraining>.Failure(ProgramErrors.ReadyGone);

        var date = startsOn;
        var days = new List<ProgramDay>(ready.Days.Count);
        // read again as the board keeps them: with their assuntos and, for a plan that has them, their games
        foreach (var day in AsTaken(course, await programDays.ReadAsync(courseId, cancellationToken), await blockedVideos.ListAsync(cancellationToken)))
        {
            while (weekdaysOnly && date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) date = date.AddDays(1);
            days.Add(day with { Date = date });
            date = date.AddDays(1);
        }

        return Result<ReadyTraining>.Success(ready with { Days = days });
    }

    private async Task<(IReadOnlyList<PlatformCourse> Courses, IReadOnlySet<Guid> Blocked)> OfferedAsync(CancellationToken cancellationToken)
    {
        var hidden = await plan.HiddenSubjectsAsync(cancellationToken);
        var blocked = await blockedVideos.ListAsync(cancellationToken);
        var open = (await catalog.ListAsync(cancellationToken))
            .Where(course => course.TenantId is null && course.Status == PlatformCourseStatus.Published && !hidden.Contains(course.Id))
            .Where(course => AsTaken(course, TitlesOf(course), blocked).Count is > 0 and <= ProgramLimits.MaximumDays)
            .ToArray();
        var marked = open.Where(course => course.IsReadySipat).ToArray();
        return (marked.Length > 0 ? marked : open, blocked);
    }

    private static IReadOnlyList<ProgramDay> TitlesOf(PlatformCourse course) =>
        (course.Lessons ?? []).Select(lesson => new ProgramDay(lesson.Id, lesson.Title, null, null, lesson.VideoIds, [])).ToArray();

    /// <summary>
    /// The days a training of the operation comes to a company with: the videos the company can use, as many to a day as a
    /// day takes, and no day without one of ours to watch. One never split in Títulos is a single day, with everything in it.
    /// </summary>
    private static IReadOnlyList<ProgramDay> AsTaken(PlatformCourse course, IReadOnlyList<ProgramDay> titles, IReadOnlySet<Guid> blocked)
    {
        var usable = course.Videos.Where(video => video.Status == PlatformVideoStatus.Ready && !blocked.Contains(video.Id)).ToDictionary(video => video.Id);
        var split = titles.Any(title => title.VideoIds.Count > 0) ? titles
            : [new ProgramDay(Guid.NewGuid(), course.Title, null, null, course.Videos.Select(video => video.Id).ToArray(), [])];
        return split
            .SelectMany(title => title.VideoIds.Where(usable.ContainsKey).Chunk(ProgramLimits.MaximumVideosPerDay)
                .Select((videos, part) => part == 0 ? title with { VideoIds = videos } : title with { VideoIds = videos, GameIds = [], GamePlaces = [] }))
            .Where(day => day.VideoIds.Any(id => !CatalogVideoKinds.IsBonus(usable[id])))
            // a name nobody typed ("Dia 2") follows the place the day has now
            .Select((day, index) => day with
            {
                Id = Guid.NewGuid(),
                Title = UntypedName().IsMatch(day.Title) ? $"Dia {index + 1}"
                    : day.Title.Length > ProgramLimits.MaximumDayTitleLength ? day.Title[..ProgramLimits.MaximumDayTitleLength] : day.Title,
            })
            .ToArray();
    }

    [GeneratedRegex("^(Dia|Módulo) [0-9]+$")]
    private static partial Regex UntypedName();
}
