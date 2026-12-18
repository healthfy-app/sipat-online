using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application;

public sealed record AuditRecord(
    string ActorId,
    TenantId? TenantId,
    string Action,
    string SubjectType,
    string SubjectId,
    DateTimeOffset OccurredAt,
    // what changed, in a few words (for example "old→new"); null when the action says it all
    string? Detail = null);
