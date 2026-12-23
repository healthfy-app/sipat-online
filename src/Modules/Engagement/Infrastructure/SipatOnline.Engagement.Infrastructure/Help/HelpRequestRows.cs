using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Infrastructure.Persistence.Engagement.Help;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>A request between its row and the domain: read as it is, and what changed written back onto the row.</summary>
public static class HelpRequestRows
{
    public static HelpRequest ToDomain(HelpRequestEntity row) => new(row.Id, row.TenantId, row.RequesterId, row.ToOperation, row.OriginId, row.Subject, row.Excerpt,
        row.Status, row.OpenedAt, row.LastMessageAt, row.WaitingSince, row.FirstAnsweredAt, row.ClosedAt, row.ClosedBy, row.LastAnswerId, row.RequesterReadId,
        row.Page, row.Device, row.ArticleId);

    public static HelpRequestEntity NewRow(HelpRequest request)
    {
        var row = new HelpRequestEntity
        {
            TenantId = request.TenantId,
            RequesterId = request.RequesterId,
            ToOperation = request.ToOperation,
            OriginId = request.OriginId,
            Subject = request.Subject,
            Excerpt = request.Excerpt,
            OpenedAt = request.OpenedAt,
            Page = request.Page,
            Device = request.Device
        };
        CopyTo(request, row);
        return row;
    }

    /// <summary>Only what may change once a request is open.</summary>
    public static void CopyTo(HelpRequest request, HelpRequestEntity row)
    {
        row.Status = request.Status;
        row.LastMessageAt = request.LastMessageAt;
        row.WaitingSince = request.WaitingSince;
        row.FirstAnsweredAt = request.FirstAnsweredAt;
        row.ClosedAt = request.ClosedAt;
        row.ClosedBy = request.ClosedBy;
        row.LastAnswerId = request.LastAnswerId;
        row.RequesterReadId = request.RequesterReadId;
        row.ArticleId = request.ArticleId;
    }

    public static HelpMessageEntity NewRow(HelpEntry entry) => new()
    {
        RequestId = entry.RequestId,
        TenantId = entry.TenantId,
        AuthorId = entry.AuthorId,
        Side = entry.Side,
        Body = entry.Body,
        SentAt = entry.SentAt
    };

    public static HelpEntry ToDomain(HelpMessageEntity row) => new(row.Id, row.RequestId, row.TenantId, row.AuthorId, row.Side, row.Body, row.SentAt);
}
