namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>A video many watched and few liked: worth a look.</summary>
public sealed record VideoLikeAttention(string Reference, string Title, string? Picture, string? Frame, int Viewers, int Likes, int Rate);
