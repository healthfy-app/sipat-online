namespace SipatOnline.Learning.Application.Programs;

/// <summary>A company's training as its days see it: whose it is, its content and where it stands.</summary>
public sealed record ProgramTraining(
    Guid Id, Guid TenantId, Guid CourseId, bool Cancelled, bool Published, DateTimeOffset StartsAt, DateTimeOffset EndsAt);
