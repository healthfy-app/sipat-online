namespace SipatOnline.Infrastructure.Persistence.Learning.Distribution;

public sealed class LearningAssignmentEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid TrackId { get; set; }

    public Guid ParticipantId { get; set; }

    public DateTimeOffset AssignedAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }
}
