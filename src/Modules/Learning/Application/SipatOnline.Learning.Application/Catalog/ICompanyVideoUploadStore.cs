namespace SipatOnline.Learning.Application.Catalog;

/// <summary>Which company opened each upload it sends straight to the bucket, and the room the company has.</summary>
public interface ICompanyVideoUploadStore
{
    Task RecordAsync(Guid videoId, Guid companyId, DateTimeOffset startedAt, CancellationToken ct);

    /// <summary>Whether <paramref name="companyId"/> opened the upload of <paramref name="videoId"/> and has not closed it.</summary>
    Task<bool> IsOfAsync(Guid videoId, Guid companyId, CancellationToken ct);

    Task ForgetAsync(Guid videoId, CancellationToken ct);

    /// <summary>The company's own videos, without <paramref name="except"/>, and its room.</summary>
    Task<CompanyVideoRoom> RoomAsync(Guid companyId, Guid except, CancellationToken ct);
}
