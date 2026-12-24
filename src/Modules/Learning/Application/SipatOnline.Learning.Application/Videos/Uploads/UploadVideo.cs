using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>A video sent through the API in one form: stored (or left for the conversion) and put in the library.</summary>
public sealed class UploadVideo(VideoAcceptance acceptance, NewVideos newVideos, IVideoConversionQueue conversion, IPlatformCourseVideoStorage storage)
    : IUseCase<UploadVideoCommand, PlatformCourseVideo>
{
    public async Task<Result<PlatformCourseVideo>> HandleAsync(UploadVideoCommand command, CancellationToken cancellationToken)
    {
        var accepted = await acceptance.AcceptAsync(command.Details, cancellationToken);
        if (!accepted.IsSuccess) return accepted.Error;

        var videoId = Guid.NewGuid();
        var (content, contentType, size) = command.File;
        var stored = newVideos.Converts
            ? await conversion.SaveSourceAsync(videoId, content, contentType, size, cancellationToken)
            : await storage.SaveAsync(videoId, content, contentType, size, cancellationToken);
        if (!stored.IsSuccess) return stored.Error;

        var registered = false;
        try
        {
            var video = await newVideos.RegisterAsync(videoId, accepted.Value, stored.Value, replacesUploading: false, cancellationToken);
            registered = video.IsSuccess;
            return video;
        }
        finally
        {
            if (!registered) await DiscardAsync(videoId);
        }
    }

    /// <summary>The file of a video that did not reach the library is nobody's.</summary>
    private Task DiscardAsync(Guid videoId) => newVideos.Converts
        ? conversion.DiscardSourceAsync(videoId, CancellationToken.None)
        : storage.DeleteAsync(videoId, CancellationToken.None);
}
