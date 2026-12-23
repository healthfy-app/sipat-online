namespace SipatOnline.Infrastructure.Persistence.Learning.Certificates;

public sealed class ParticipationCertificateEntity
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid ParticipantId { get; set; }
    public Guid SipatEventId { get; set; }
    public string SnapshotJson { get; set; } = "";
    // copies of the snapshot's issue date, title and demonstration mark, so a list of certificates need not read every
    // snapshot (each one carries the company's logo)
    public DateTimeOffset IssuedAt { get; set; }
    public string EventTitle { get; set; } = "";
    public bool IsDemonstration { get; set; }
    /// <summary>Where the PDF is kept (the module's archive says how the tree is made); null until the archive has saved it.</summary>
    public string? ArchiveKey { get; set; }
}
