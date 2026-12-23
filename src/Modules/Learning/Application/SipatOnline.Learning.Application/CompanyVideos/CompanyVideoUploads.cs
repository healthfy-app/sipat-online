using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>
/// The uploads a company sends straight to the bucket. The bucket knows only the video id, so the company that opened an
/// upload is kept with it: another company that learns the id cannot send its parts, conclude it as its own or give it
/// up. The room of the plan is checked again when the upload is concluded, with the size the bucket really holds: what
/// the browser said at the start may be wrong, and two uploads started together both passed the first check.
/// </summary>
public sealed class CompanyVideoUploads(
    ICompanyVideoUploadStore uploads, ICompanyVideoAccounts accounts, IDirectVideoUploadStore bucket, IVideoLibraryReads library, TimeProvider clock)
{
    /// <summary>The upload <paramref name="videoId"/> was opened by <paramref name="company"/>.</summary>
    public Task OpenedAsync(Guid videoId, TenantId company, CancellationToken ct) =>
        uploads.RecordAsync(videoId, company.Value, clock.GetUtcNow(), ct);

    /// <summary>Success only for the company that opened the upload; any other is told it does not exist.</summary>
    public async Task<Result<Done>> OwnAsync(Guid videoId, TenantId company, CancellationToken ct) =>
        videoId != Guid.Empty && await uploads.IsOfAsync(videoId, company.Value, ct)
            ? Done.Success
            : CompanyVideoErrors.UploadNotFound;

    /// <summary>
    /// Before the upload becomes a video: it is the company's, and what arrived fits in its room. One that does not fit
    /// is removed from the bucket, so it takes no room and cannot be concluded later.
    /// </summary>
    public async Task<Result<Done>> CheckCompletionAsync(Guid videoId, TenantId company, CancellationToken ct)
    {
        var own = await OwnAsync(videoId, company, ct);
        if (!own.IsSuccess) return own;
        // already a video (a conclusion asked again): the library answers that, and the file it uses stays where it is
        if (await library.FindAsync(videoId, ct) is { Status: not PlatformVideoStatus.Uploading }) return own;
        // nothing arrived: the library answers that, as for the operation
        if (await bucket.InspectAsync(videoId, ct) is not { } uploaded) return own;
        var room = await accounts.RoomAsync(company.Value, except: videoId, ct);
        if (room.Fits(uploaded.SizeBytes)) return own;
        await bucket.DeleteAsync(videoId, CancellationToken.None);
        await uploads.ForgetAsync(videoId, CancellationToken.None);
        return CompanyVideoErrors.QuotaExceeded(room.UsedBytes, room.QuotaBytes);
    }

    /// <summary>The upload was given up: nobody sends to it again.</summary>
    public Task ClosedAsync(Guid videoId, CancellationToken ct) => uploads.ForgetAsync(videoId, ct);
}
