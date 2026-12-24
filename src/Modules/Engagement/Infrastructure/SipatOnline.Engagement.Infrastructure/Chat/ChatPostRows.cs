using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Infrastructure.Persistence.Engagement.Chat;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>A message from its row to the domain.</summary>
public static class ChatPostRows
{
    public static ChatPost ToDomain(ChatMessageEntity row) => new(row.Id, new ChatVoice(row.TenantId, row.AuthorId, row.FromOperation), row.UnitId, row.Body, row.SentAt,
        new ChatPostModeration(row.RemovedAt, row.RemovedBy, row.RemovalReason, row.HiddenAt, row.PreservedAt, row.PreservedReason));
}
