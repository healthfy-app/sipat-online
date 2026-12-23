using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Help;

public sealed class HelpMessageEntity
{
    public long Id { get; set; }

    public long RequestId { get; set; }

    public Guid TenantId { get; set; }

    public Guid AuthorId { get; set; }

    public HelpSide Side { get; set; }

    public string Body { get; set; } = string.Empty;

    public DateTimeOffset SentAt { get; set; }
}
