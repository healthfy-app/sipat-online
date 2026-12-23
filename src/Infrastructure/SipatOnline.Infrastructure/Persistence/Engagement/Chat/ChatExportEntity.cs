namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

/// <summary>One file of a company's chat taken out by the operation: who, for whom, why, what period, and the hash of the file.</summary>
public sealed class ChatExportEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid? UnitId { get; set; }

    public bool AllGroups { get; set; }

    public DateOnly FromDate { get; set; }

    public DateOnly ToDate { get; set; }

    public string RequestedBy { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public int MessageCount { get; set; }

    /// <summary>SHA-256 of the exact file that was handed over: it proves later that the file was not changed.</summary>
    public string Sha256 { get; set; } = string.Empty;

    public Guid ExportedBy { get; set; }

    public DateTimeOffset ExportedAt { get; set; }
}
