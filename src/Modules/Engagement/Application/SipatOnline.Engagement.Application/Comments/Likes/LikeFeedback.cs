namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The words of a like: who wrote them, where and when.</summary>
public sealed record LikeFeedback(string Video, Guid CompanyId, Guid PersonId, string Body, DateTimeOffset At);
