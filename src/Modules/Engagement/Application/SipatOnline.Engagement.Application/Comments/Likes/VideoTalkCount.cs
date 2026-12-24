namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>What was said under one video in the period: the comments, and the answers to them. Only what everyone still reads.</summary>
public sealed record VideoTalkCount(string Video, int Comments, int Answers);
