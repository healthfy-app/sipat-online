using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>
/// Opens an upload in parts straight to the bucket: after a lost connection or a reload it resumes from the parts already
/// there. Without a ticket, direct upload is off and the browser uses the multipart form.
/// </summary>
public sealed class StartChunkedVideoUpload(
    CatalogAccess access, NewVideos newVideos, IChunkedVideoUploadStore bucket, IVideoLibraryStore library)
    : IUseCase<StartChunkedVideoUploadCommand, ChunkedUploadOpening>
{
    public async Task<Result<ChunkedUploadOpening>> HandleAsync(StartChunkedVideoUploadCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.SendVideos, command.OwnerId);
        if (!permission.IsSuccess) return permission.Error;
        if (VideoFileCheck.Refuse(command.ContentType, command.SizeBytes) is { } refused) return refused;
        if (!bucket.IsEnabled) return Result<ChunkedUploadOpening>.Success(new ChunkedUploadOpening(null));

        var videoId = Guid.NewGuid();
        var uploadId = await bucket.StartAsync(videoId, command.ContentType!, cancellationToken);
        await AnnounceAsync(videoId, command, cancellationToken);
        return Result<ChunkedUploadOpening>.Success(new ChunkedUploadOpening(new ChunkedUploadStart(
            videoId, uploadId, VideoUploadParts.SizeBytes, VideoUploadParts.CountFor(command.SizeBytes))));
    }

    /// <summary>
    /// With a title, the video shows in the library as "Uploading" until <see cref="CompleteVideoUpload"/> puts the real one
    /// in its place. A title or a duration that will be refused then only leaves it out of the list now.
    /// </summary>
    private async Task AnnounceAsync(Guid videoId, StartChunkedVideoUploadCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Title)) return;
        var details = new NewVideoDetails(command.Title, Math.Max(command.DurationMilliseconds ?? 1, 1), OwnerId: command.OwnerId);
        var accepted = await newVideos.AcceptAsync(details, cancellationToken);
        if (!accepted.IsSuccess) return;
        await library.AddAsync(
            new PlatformCourseVideo(
                videoId, accepted.Value.Title, command.ContentType!, command.SizeBytes, accepted.Value.DurationMilliseconds, access.Now, [],
                Status: PlatformVideoStatus.Uploading, OwnerTenantId: command.OwnerId),
            courseId: null, cancellationToken);
    }
}
