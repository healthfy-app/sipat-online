namespace SipatOnline.Learning.Domain.Progress;

/// <summary>Who plays what: the person, the lesson they play it in, the video of the library and how long it is.</summary>
public sealed record GrantedVideo(Guid ParticipantId, Guid LessonId, Guid VideoId, long DurationMilliseconds);
