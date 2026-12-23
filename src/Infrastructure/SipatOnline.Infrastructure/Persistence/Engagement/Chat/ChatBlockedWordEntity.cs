using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

/// <summary>A word the operation does not let through, for every company.</summary>
public sealed class ChatBlockedWordEntity
{
    public Guid Id { get; set; }

    public string Word { get; set; } = string.Empty;

    /// <summary>The word as it is compared (see <see cref="WordFilter.Key"/>); unique.</summary>
    public string WordKey { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public Guid CreatedBy { get; set; }
}
