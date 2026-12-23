using SipatOnline.Learning.Domain.Assignments;

namespace SipatOnline.Learning.Endpoints.Tracks;

public sealed record LearningAssignmentResponse(Guid Id, Guid TrackId, Guid ParticipantId, DateTimeOffset AssignedAt)
{
    public static LearningAssignmentResponse From(LearningAssignment assignment) =>
        new(assignment.Id, assignment.TrackId, assignment.ParticipantId, assignment.AssignedAt);
}
