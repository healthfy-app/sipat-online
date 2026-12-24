using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>
/// Opens an upload in parts straight to the bucket: after a lost connection or a reload it resumes from the parts already
/// there. Without a ticket, direct upload is off and the browser uses the multipart form.
/// </summary>
public sealed class StartChunkedVideoUpload(
    CatalogAccess access, VideoAcceptance acceptance, IChunkedVideoUploadStore bucket, IVideoLibraryStore library)
    : IUseCase<StartChunkedVideoUploadCommand, ChunkedUploadOpening>
{
    public async Task<Result<ChunkedUploadOpening>> HandleAsync(StartChunkedVideoUploadCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.SendVideos, command.OwnerId);
        if (!permission.IsSuccess) return permission.Error;
        if (VideoFileCheck.Refuse(command.ContentType, command.SizeBytes) is { } refused) return refused;
        if (!bucket.IsEnabled) return Result<ChunkedUploadOpening>.Success(new ChunkedUploadOpening(null));

        // a title or a duration that would be refused at the end is refused now, before the whole file is sent for nothing
        AcceptedVideo? named = null;
        if (!string.IsNullOrWhiteSpace(command.Title))
        {
            var details = new NewVideoDetails(command.Title, Math.Max(command.DurationMilliseconds ?? 1, 1), OwnerId: command.OwnerId);
            var accepted = await acceptance.AcceptAsync(details, cancellationToken);
            if (!accepted.IsSuccess) return accepted.Error;
            named = accepted.Value;
        }

        var videoId = Guid.NewGuid();
        var uploadId = await bucket.StartAsync(videoId, command.ContentType!, cancellationToken);
        if (named is not null) await library.AddAsync(Coming(videoId, named, command), cancellationToken);
        return Result<ChunkedUploadOpening>.Success(new ChunkedUploadOpening(new ChunkedUploadStart(
            videoId, uploadId, VideoUploadParts.SizeBytes, VideoUploadParts.CountFor(command.SizeBytes))));
    }

    /// <summary>With a title, the video shows in the library as "Uploading" until <see cref="CompleteVideoUpload"/> puts the real one in its place.</summary>
    private PlatformCourseVideo Coming(Guid videoId, AcceptedVideo named, StartChunkedVideoUploadCommand command) => new(
        videoId, named.Title, command.ContentType!, command.SizeBytes, named.DurationMilliseconds, access.Now, [],
        Status: PlatformVideoStatus.Uploading, OwnerTenantId: command.OwnerId);
}
