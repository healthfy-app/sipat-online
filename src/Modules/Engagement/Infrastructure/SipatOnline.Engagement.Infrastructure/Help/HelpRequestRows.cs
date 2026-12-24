using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Infrastructure.Persistence.Engagement.Help;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>A request and its messages, between their rows and the domain.</summary>
public static class HelpRequestRows
{
    public static HelpRequest ToDomain(HelpRequestEntity row) => new(row.Id,
        new HelpRequester(row.TenantId, row.RequesterId, row.ToOperation),
        new HelpMatter(row.Subject, row.Excerpt, row.OriginId, row.Page, row.Device),
        new HelpTurn(row.Status, row.OpenedAt, row.LastMessageAt, row.WaitingSince, row.FirstAnsweredAt, row.ClosedAt, row.ClosedBy),
        new HelpAnswers(row.LastAnswerId, row.RequesterReadId, row.ArticleId));

    public static HelpRequestEntity NewRow(HelpRequest request) => new()
    {
        TenantId = request.TenantId,
        RequesterId = request.RequesterId,
        ToOperation = request.ToOperation,
        OriginId = request.OriginId,
        Subject = request.Subject,
        Excerpt = request.Excerpt,
        Status = request.Status,
        OpenedAt = request.OpenedAt,
        LastMessageAt = request.LastMessageAt,
        WaitingSince = request.WaitingSince,
        Page = request.Page,
        Device = request.Device
    };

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
