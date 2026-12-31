namespace SipatOnline.Engagement.Application.Comments.Observation;

public sealed record ObservedCommentsQuery(Guid TrackId, Guid LessonId, long? Before);
