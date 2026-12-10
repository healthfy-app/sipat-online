namespace SipatOnline.Engagement.Application.Comments.Threads;

/// <summary>A comment under the video, or an answer when <paramref name="ParentId"/> is given.</summary>
public sealed record SendCommentCommand(Guid TrackId, Guid LessonId, string? Text, long? ParentId);
