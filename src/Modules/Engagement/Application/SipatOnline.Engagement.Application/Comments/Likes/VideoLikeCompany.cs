namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>A company in the operation's view of the likes, with how many likes its people gave.</summary>
public sealed record VideoLikeCompany(Guid Id, string Name, int Likes);
