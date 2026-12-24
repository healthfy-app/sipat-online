using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos.Pictures;

/// <summary>
/// The picture that shows on the card of a video instead of a frame of the video itself. Answers when it was set: its
/// address changes with that.
/// </summary>
public sealed class SetVideoPicture(ChangeableVideos videos, IVideoPictureStore pictures, TimeProvider clock)
    : IUseCase<SetVideoPictureCommand, DateTimeOffset>
{
    public async Task<Result<DateTimeOffset>> HandleAsync(SetVideoPictureCommand command, CancellationToken cancellationToken)
    {
        var video = await videos.FindAsync(command.VideoId, command.OwnerId, cancellationToken);
        if (!video.IsSuccess) return video.Error;
        if (command.Data is not { } data || !CoverImageRules.IsSizeValid(data.Length)) return VideoErrors.PictureSizeInvalid;
        if (CoverImageRules.TypeOf(data) is not { } contentType) return VideoErrors.PictureContentInvalid;

        var now = clock.GetUtcNow();
        return await videos.ChangeAsync(command.VideoId, "learning.platform_course.video_picture_set", async token =>
        {
            await pictures.SetAsync(command.VideoId, new VideoPicture(data, contentType), now, token);
            return Result<DateTimeOffset>.Success(now);
        }, cancellationToken);
    }
}
