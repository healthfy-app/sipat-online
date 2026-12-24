namespace SipatOnline.Infrastructure.Persistence.Tenancy;

/// <summary>
/// A change of a company's last open day: the day it had, the day it got, who moved it and where it came from. It is what the
/// operation reads as the times a company was opened again. Nothing rewrites it.
/// </summary>
public sealed class CompanyAccessChangeEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    /// <summary>Null when the company had no term.</summary>
    public DateOnly? PreviousUntil { get; set; }

    /// <summary>Null when the company was left with no term.</summary>
    public DateOnly? NewUntil { get; set; }

    public DateTimeOffset ChangedAt { get; set; }

    public string ActorId { get; set; } = string.Empty;

    /// <summary>The number of the origin (AccessOrigin, in the Tenancy module).</summary>
    public int Origin { get; set; }

    /// <summary>What the operation typed for it, when it did.</summary>
    public string? Reason { get; set; }

    /// <summary>The operation opened a closed company again.</summary>
    public bool IsReopening { get; set; }
}
