using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Assignments;

public sealed class LearningAssignment
{
    private LearningAssignment(
        Guid id,
        TenantId tenantId,
        Guid trackId,
        Guid participantId,
        DateTimeOffset assignedAt)
    {
        Id = id;
        TenantId = tenantId;
        TrackId = trackId;
        ParticipantId = participantId;
        AssignedAt = assignedAt.ToUniversalTime();
    }

    public Guid Id { get; }

    public TenantId TenantId { get; }

    public Guid TrackId { get; }

    public Guid ParticipantId { get; }

    public DateTimeOffset AssignedAt { get; }

    public static Result<LearningAssignment> Create(
        TenantId tenantId,
        Guid trackId,
        Guid participantId,
        DateTimeOffset assignedAt)
    {
        if (tenantId.IsEmpty || trackId == Guid.Empty || participantId == Guid.Empty)
        {
            return LearningAssignmentErrors.IdentitiesRequired;
        }

        if (assignedAt == default)
        {
            return LearningAssignmentErrors.DateRequired;
        }

        return Result<LearningAssignment>.Success(
            new LearningAssignment(Guid.NewGuid(), tenantId, trackId, participantId, assignedAt));
    }
}
