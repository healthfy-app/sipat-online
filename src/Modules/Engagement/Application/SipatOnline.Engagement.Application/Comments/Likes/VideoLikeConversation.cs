namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>Everything said about one video: every feedback of its likes and every comment under it, with the conversations.</summary>
public sealed record VideoLikeConversation(IReadOnlyList<VideoLikeWords> Feedback, IReadOnlyList<VideoLikeThread> Comments);
