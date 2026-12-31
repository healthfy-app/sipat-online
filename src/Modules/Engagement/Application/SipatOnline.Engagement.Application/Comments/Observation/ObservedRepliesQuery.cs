namespace SipatOnline.Engagement.Application.Comments.Observation;

public sealed record ObservedRepliesQuery(long CommentId, long? After);
