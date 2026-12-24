namespace SipatOnline.Engagement.Domain.Comments;

/// <summary>Who says something under a video, in which company, and as whom: themselves, the operation or the company.</summary>
/// <param name="FromCompany">The company's administration, or a coordinator, answering as it.</param>
public sealed record CommentVoice(Guid TenantId, Guid AuthorId, bool FromOperation, bool FromCompany);
