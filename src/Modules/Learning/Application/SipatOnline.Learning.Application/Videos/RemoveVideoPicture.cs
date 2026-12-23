using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>Takes the picture of a video off: its card shows a frame of the video again.</summary>
public sealed class RemoveVideoPicture(ChangeableVideos videos, IVideoPictureStore pictures) : IUseCase<RemoveVideoPictureCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveVideoPictureCommand command, CancellationToken cancellationToken)
    {
        var video = await videos.FindAsync(command.VideoId, command.OwnerId, cancellationToken);
        if (!video.IsSuccess) return video.Error;
        await pictures.RemoveAsync(command.VideoId, cancellationToken);
        return Done.Success;
    }
}
