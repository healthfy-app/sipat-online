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
    string? Detail = null)
{
    /// <summary>What the history keeps of a detail: a longer one is not kept, and the change fails with it.</summary>
    public const int MaximumDetailLength = 500;
}
