namespace SipatOnline.Infrastructure.Persistence.Learning.Catalog;

/// <summary>
/// An assunto of the catalog that belongs to one company: its internal videos, put on the platform by the operator.
/// Only that company sees it, and only while its plan includes internal videos (Diamante). No row means the assunto is for everyone.
/// </summary>
public sealed class CompanySubjectEntity
{
    public Guid CourseId { get; set; }

    public Guid TenantId { get; set; }
}
