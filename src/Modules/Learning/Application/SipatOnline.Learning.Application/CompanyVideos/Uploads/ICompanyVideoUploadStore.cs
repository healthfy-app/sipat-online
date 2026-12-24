namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>Which company opened each upload it sends straight to the bucket.</summary>
public interface ICompanyVideoUploadStore
{
    Task RecordAsync(Guid videoId, Guid companyId, DateTimeOffset startedAt, CancellationToken ct);

    /// <summary>Whether <paramref name="companyId"/> opened the upload of <paramref name="videoId"/> and has not closed it.</summary>
    Task<bool> IsOfAsync(Guid videoId, Guid companyId, CancellationToken ct);

    Task ForgetAsync(Guid videoId, CancellationToken ct);
}
