using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The refusals of the videos a company sends itself.</summary>
public static class CompanyVideoErrors
{
    /// <summary>Another company's upload is answered the same way, so an id learned elsewhere says nothing.</summary>
    public static DomainError UploadNotFound { get; } =
        new("company_videos.upload_not_found", "Envio não encontrado. Envie o vídeo de novo.", ErrorKind.NotFound);

    public static DomainError QuotaExceeded(long usedBytes, long quotaBytes) =>
        new("company_videos.quota_exceeded", CompanyVideoQuota.Exceeded(usedBytes, quotaBytes), ErrorKind.Conflict);
}
