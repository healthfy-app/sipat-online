namespace SipatOnline.Engagement.Application.Comments.Likes;

public sealed record SaveVideoLikeCommand(Guid TrackId, Guid LessonId, bool Liked);
