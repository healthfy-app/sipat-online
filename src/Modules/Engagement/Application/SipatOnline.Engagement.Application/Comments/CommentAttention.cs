namespace SipatOnline.Engagement.Application.Comments;

/// <summary>What waits for someone of the company: the comments reported and the questions nobody of it answered.</summary>
public sealed record CommentAttention(int Reported, int Questions);
