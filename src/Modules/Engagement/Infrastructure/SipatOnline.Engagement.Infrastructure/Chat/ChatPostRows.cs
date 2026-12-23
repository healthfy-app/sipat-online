using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>A message from its row to the domain.</summary>
public static class ChatPostRows
{
    public static ChatPost ToDomain(ChatMessageEntity row) => ChatPost.Read(row.Id, row.TenantId, row.UnitId, row.AuthorId, row.FromOperation, row.Body, row.SentAt,
        row.RemovedAt, row.RemovedBy, row.RemovalReason, row.HiddenAt, row.PreservedAt, row.PreservedReason);
}
