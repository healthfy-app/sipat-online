namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The like of a comment after a tap: whether the person likes it now and how many do.</summary>
public sealed record CommentLike(bool Liked, int Likes);
