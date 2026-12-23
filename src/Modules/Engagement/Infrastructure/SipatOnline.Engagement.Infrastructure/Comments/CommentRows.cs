using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>A comment between its row and the domain.</summary>
public static class CommentRows
{
    public static CommentEntry ToDomain(VideoCommentEntity row) => new(row.Id, row.TenantId, row.SipatEventId, row.VideoReference, row.VideoTitle, row.ParentId,
        row.AuthorId, row.FromOperation, row.FromCompany, row.Body, row.SentAt, row.RemovedAt, row.RemovedBy, row.HiddenAt, row.PreservedAt);

    public static VideoCommentEntity NewRow(CommentEntry entry) => new()
    {
        TenantId = entry.TenantId,
        SipatEventId = entry.TrainingId,
        VideoReference = entry.Video,
        VideoTitle = entry.VideoTitle,
        ParentId = entry.ParentId,
        AuthorId = entry.AuthorId,
        FromOperation = entry.FromOperation,
        FromCompany = entry.FromCompany,
        Body = entry.Body,
        IsQuestion = entry.IsQuestion,
        SentAt = entry.SentAt
    };
}
