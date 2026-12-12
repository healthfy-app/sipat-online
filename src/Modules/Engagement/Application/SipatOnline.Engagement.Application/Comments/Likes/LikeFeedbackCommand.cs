namespace SipatOnline.Engagement.Application.Comments.Likes;

public sealed record LikeFeedbackCommand(Guid TrackId, Guid LessonId, string? Text);
