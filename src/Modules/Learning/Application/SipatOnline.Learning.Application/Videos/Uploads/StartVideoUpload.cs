using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos.Playing;

namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>
/// Says how the browser sends a video. With direct upload on, issues a new video id and a presigned PUT for it; nothing is
/// stored until <see cref="CompleteVideoUpload"/> verifies what the browser sent.
/// </summary>
public sealed class StartVideoUpload(CatalogAccess access, IDirectVideoUploadStore bucket, VideoLinkOptions options)
    : IUseCase<StartVideoUploadCommand, DirectUploadStart>
{
    public async Task<Result<DirectUploadStart>> HandleAsync(StartVideoUploadCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.SendVideos, command.OwnerId);
        if (!permission.IsSuccess) return permission.Error;
        if (VideoFileCheck.Refuse(command.ContentType, command.SizeBytes) is { } refused) return refused;
        if (!bucket.IsEnabled) return Result<DirectUploadStart>.Success(new DirectUploadStart(DirectUploadStart.Multipart, null));

        var ticket = await bucket.CreateAsync(Guid.NewGuid(), command.ContentType!, options.DirectUpload, cancellationToken);
        return Result<DirectUploadStart>.Success(new DirectUploadStart(DirectUploadStart.Direct, ticket));
    }
}
