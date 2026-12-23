namespace SipatOnline.Infrastructure.Persistence.Learning.Distribution;

public sealed class LearningContentSnapshotEntity
{
    public Guid RevisionId { get; set; }
    public Guid TenantId { get; set; }
    public Guid SourceCourseId { get; set; }
    public string ContentJson { get; set; } = "";
    public byte[]? CoverData { get; set; }
    public string? CoverContentType { get; set; }
}
