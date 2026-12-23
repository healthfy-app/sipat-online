namespace SipatOnline.Learning.Application.Playback;

public sealed record StartPlaybackCommand(Guid TrackId, Guid LessonId);
