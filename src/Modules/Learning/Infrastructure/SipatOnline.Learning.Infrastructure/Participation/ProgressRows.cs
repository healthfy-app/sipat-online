using System.Text.Json;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Infrastructure.Participation;

/// <summary>What a participant watched of a video, between its table and the module.</summary>
internal static class ProgressRows
{
    public static LearningProgress ToDomain(LearningProgressEntity row) => LearningProgress.Reconstitute(
            row.Id,
            new TenantId(row.TenantId),
            row.ParticipantId,
            row.TrackId,
            row.RevisionId,
            row.LessonId,
            row.DurationMilliseconds,
            row.CompletionThresholdPercent,
            row.LastPlaybackPositionMilliseconds,
            row.FirstStartedAt,
            row.LastAccessedAt,
            row.CompletedAt,
            Ranges(row.WatchedRangesJson))
        .Kept("progress", row.Id);

    public static LearningProgressEntity ToEntity(LearningProgress progress)
    {
        var row = new LearningProgressEntity
        {
            Id = progress.Id,
            TenantId = progress.TenantId.Value,
            ParticipantId = progress.ParticipantId,
            TrackId = progress.TrackId,
            RevisionId = progress.RevisionId,
            LessonId = progress.LessonId,
            DurationMilliseconds = progress.DurationMilliseconds,
            CompletionThresholdPercent = progress.CompletionThresholdPercent,
            FirstStartedAt = progress.FirstStartedAt
        };
        Write(progress, row);
        return row;
    }

    /// <summary>What a save changes; the rest is written once, when the progress starts.</summary>
    public static void Write(LearningProgress progress, LearningProgressEntity row)
    {
        row.LastPlaybackPositionMilliseconds = progress.LastPlaybackPositionMilliseconds;
        row.WatchedRangesJson = Json(progress.WatchedRanges);
        row.LastAccessedAt = progress.LastAccessedAt;
        row.CompletedAt = progress.CompletedAt;
    }

    public static IReadOnlyList<WatchedRange> Ranges(string json) => JsonSerializer.Deserialize<WatchedRange[]>(json) ?? [];

    public static string Json(IReadOnlyList<WatchedRange> ranges) => JsonSerializer.Serialize(ranges);
}
