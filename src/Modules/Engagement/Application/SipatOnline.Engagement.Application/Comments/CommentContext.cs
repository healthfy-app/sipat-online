namespace SipatOnline.Engagement.Application.Comments;

/// <summary>The comment an answer was given to, for the answer to make sense on its own.</summary>
public sealed record CommentContext(string Author, string Body);
