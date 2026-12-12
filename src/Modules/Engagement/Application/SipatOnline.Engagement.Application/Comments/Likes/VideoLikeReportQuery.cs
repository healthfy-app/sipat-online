namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>Of one company only, and of the last days only, when given.</summary>
public sealed record VideoLikeReportQuery(Guid? CompanyId, int? Days);
