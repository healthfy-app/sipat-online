using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>A message between its row and the domain.</summary>
public static class ChatPostRows
{
    public static ChatPost ToDomain(ChatMessageEntity row) => ChatPost.Read(row.Id, row.TenantId, row.UnitId, row.AuthorId, row.FromOperation, row.Body, row.SentAt,
        row.RemovedAt, row.RemovedBy, row.RemovalReason, row.HiddenAt, row.PreservedAt, row.PreservedReason);

    public static ChatMessageEntity NewRow(ChatPost post) => new()
    {
        TenantId = post.TenantId,
        UnitId = post.UnitId,
        AuthorId = post.AuthorId,
        FromOperation = post.FromOperation,
        Body = post.Body,
        SentAt = post.SentAt
    };

    /// <summary>Only what may change once a message is kept.</summary>
    public static void CopyTo(ChatPost post, ChatMessageEntity row)
    {
        (row.RemovedAt, row.RemovedBy, row.RemovalReason) = (post.RemovedAt, post.RemovedBy, post.RemovalReason);
        (row.HiddenAt, row.PreservedAt, row.PreservedReason) = (post.HiddenAt, post.PreservedAt, post.PreservedReason);
    }
}
