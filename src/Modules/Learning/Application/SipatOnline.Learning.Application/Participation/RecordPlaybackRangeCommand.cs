namespace SipatOnline.Learning.Application.Participation;

public sealed record RecordPlaybackRangeCommand(
    Guid TrackId,
    Guid LessonId,
    Guid SessionId,
    long StartMilliseconds,
    long EndMilliseconds,
    long PositionMilliseconds);
