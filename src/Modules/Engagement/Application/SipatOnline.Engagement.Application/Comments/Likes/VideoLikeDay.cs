namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>How many likes came on one day (the day as it is in Brazil).</summary>
public sealed record VideoLikeDay(DateOnly Day, int Likes);
