using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>
/// The uploads a company sends straight to the bucket. The bucket knows only the video id, so the company that opened an
/// upload is kept with it: another company that learns the id cannot send its parts, conclude it as its own or give it up.
/// </summary>
public sealed class CompanyVideoUploads(ICompanyVideoUploadStore uploads, TimeProvider clock)
{
    /// <summary>The upload <paramref name="videoId"/> was opened by <paramref name="company"/>.</summary>
    public Task OpenedAsync(Guid videoId, TenantId company, CancellationToken ct) =>
        uploads.RecordAsync(videoId, company.Value, clock.GetUtcNow(), ct);

    /// <summary>Success only for the company that opened the upload; any other is told it does not exist.</summary>
    public async Task<Result<Done>> OwnAsync(Guid videoId, TenantId company, CancellationToken ct) =>
        videoId != Guid.Empty && await uploads.IsOfAsync(videoId, company.Value, ct)
            ? Done.Success
            : CompanyVideoErrors.UploadNotFound;

    /// <summary>The upload was given up: nobody sends to it again.</summary>
    public Task ClosedAsync(Guid videoId, CancellationToken ct) => uploads.ForgetAsync(videoId, ct);
}
