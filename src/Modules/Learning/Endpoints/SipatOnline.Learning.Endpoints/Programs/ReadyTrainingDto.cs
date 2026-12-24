using SipatOnline.Learning.Application.Programs.Ready;

namespace SipatOnline.Learning.Endpoints.Programs;

/// <summary>A training of the operation, as the company would have it.</summary>
public sealed record ReadyTrainingDto(Guid CourseId, string Title, string? CoverUrl, IReadOnlyList<ReadyDayDto> Days, int Videos, long DurationMilliseconds, bool OpensByDay)
{
    public static ReadyTrainingDto From(ReadyTraining ready) => new(
        ready.CourseId,
        ready.Title,
        ready.CoverVersion is { } version ? $"/api/admin/sipat-catalog/courses/{ready.CourseId:D}/cover?v={version}" : null,
        ready.Days.Select(day => new ReadyDayDto(day.Title, day.VideoIds)).ToArray(),
        ready.Videos,
        ready.DurationMilliseconds,
        ready.OpensByDay);
}
