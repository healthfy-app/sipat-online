namespace SipatOnline.Engagement.Application.Comments.Threads;

public sealed record VideoCommentsQuery(Guid TrackId, Guid LessonId, long? Before);
