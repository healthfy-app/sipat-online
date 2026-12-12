namespace SipatOnline.Engagement.Endpoints.Comments;

/// <summary>What a person writes under a video, or as an answer to a comment.</summary>
public sealed record CommentSendRequest(string? Text, long? ParentId = null);
