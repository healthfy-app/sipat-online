namespace SipatOnline.Learning.Application.Participation;

public sealed record SavePlaybackPositionCommand(Guid TrackId, Guid LessonId, long PositionMilliseconds);
