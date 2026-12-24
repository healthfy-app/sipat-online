using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs.Ready;

/// <summary>
/// The trainings of the operation the company can take ready: the ones marked as a ready SIPAT or, while none is
/// marked, every one published that its plan can use.
/// </summary>
public sealed class ReadyCatalog(
    ProgramAccess access,
    IProgramPlan plan,
    BlockedVideos blockedVideos,
    ICourseReads catalog,
    DayBoard board)
{
    public async Task<Result<IReadOnlyList<ReadyTraining>>> ListAsync(CancellationToken cancellationToken)
    {
        var company = access.Company();
        if (!company.IsSuccess) return Result<IReadOnlyList<ReadyTraining>>.Failure(company.Error);
        var (courses, blocked) = await OfferedAsync(cancellationToken);
        return Result<IReadOnlyList<ReadyTraining>>.Success(courses.Select(course => Ready(course, blocked)).ToArray());
    }

    /// <summary>A ready training with its days dated in a row from the first one. Nothing is written.</summary>
    public async Task<Result<ReadyTraining>> DatedAsync(Guid courseId, DateOnly startsOn, bool weekdaysOnly, CancellationToken cancellationToken)
    {
        var company = access.Company();
        if (!company.IsSuccess) return Result<ReadyTraining>.Failure(company.Error);
        var (courses, blocked) = await OfferedAsync(cancellationToken);
        if (courses.FirstOrDefault(item => item.Id == courseId) is not { } course) return Result<ReadyTraining>.Failure(ProgramErrors.ReadyGone);

        // read again as the board keeps them: with their assuntos and, for a plan that has them, their games
        var titles = await board.ReadAsync(courseId, cancellationToken);
        return Result<ReadyTraining>.Success(Ready(course, blocked) with { Days = ReadyDays.Dated(ReadyDays.Of(course, titles, blocked), startsOn, weekdaysOnly) });
    }

    private static ReadyTraining Ready(PlatformCourse course, IReadOnlySet<Guid> blocked)
    {
        var days = ReadyDays.Of(course, ReadyDays.TitlesOf(course), blocked);
        var videos = days.SelectMany(day => day.VideoIds).ToHashSet();
        return new ReadyTraining(course.Id, course.Title, course.CoverContentType is null ? null : course.CoverUpdatedAt?.ToUnixTimeMilliseconds() ?? 0,
            days, videos.Count, course.Videos.Where(video => videos.Contains(video.Id)).Sum(video => Math.Max(0, video.DurationMilliseconds)), course.OpensByDay);
    }

    private async Task<(IReadOnlyList<PlatformCourse> Courses, IReadOnlySet<Guid> Blocked)> OfferedAsync(CancellationToken cancellationToken)
    {
        var hidden = await plan.HiddenSubjectsAsync(cancellationToken);
        var blocked = await blockedVideos.ListAsync(cancellationToken);
        var open = (await catalog.ListAsync(cancellationToken))
            .Where(course => course.IsOfTheOperation && course.Status == PlatformCourseStatus.Published && !hidden.Contains(course.Id))
            .Where(course => ReadyDays.Of(course, ReadyDays.TitlesOf(course), blocked).Count is > 0 and <= ProgramLimits.MaximumDays)
            .ToArray();
        var marked = open.Where(course => course.IsReadySipat).ToArray();
        return (marked.Length > 0 ? marked : open, blocked);
    }
}
