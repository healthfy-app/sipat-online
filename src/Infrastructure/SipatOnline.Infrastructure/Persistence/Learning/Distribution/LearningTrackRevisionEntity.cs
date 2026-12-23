namespace SipatOnline.Infrastructure.Persistence.Learning.Distribution;

public sealed class LearningTrackRevisionEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid TrackId { get; set; }

    public int RevisionNumber { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? PublishedAt { get; set; }
}
