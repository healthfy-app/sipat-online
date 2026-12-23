namespace SipatOnline.Infrastructure.Persistence.Learning.Certificates;

/// <summary>The pictures of a company's certificate. A row is never changed: saving makes a new one, and each
/// certificate keeps the row it was issued with.</summary>
public sealed class CertificateTemplateEntity
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public byte[]? CoverData { get; set; }
    public string? CoverContentType { get; set; }
    public byte[]? EmblemData { get; set; }
    public string? EmblemContentType { get; set; }
    public byte[]? FooterData { get; set; }
    public string? FooterContentType { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
