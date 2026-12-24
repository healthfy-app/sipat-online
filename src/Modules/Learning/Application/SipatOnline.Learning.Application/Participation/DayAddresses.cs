namespace SipatOnline.Learning.Application.Participation;

/// <summary>Where the covers a participant sees are. Each address changes with the picture, so the browser can keep it.</summary>
public static class DayAddresses
{
    public static string Cover(Guid trackId, Guid revisionId) => $"/api/learning/tracks/{trackId:D}/cover?v={revisionId:N}";

    /// <summary>The cover of the training the day is of.</summary>
    public static string TrainingCover(Guid trackId, DateTimeOffset? changedAt) =>
        $"/api/learning/tracks/{trackId:D}/training-cover?v={changedAt?.ToUnixTimeMilliseconds() ?? 0}";
}
