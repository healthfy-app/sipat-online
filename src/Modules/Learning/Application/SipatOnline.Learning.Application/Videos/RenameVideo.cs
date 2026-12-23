using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>Changes the name of a video of the library.</summary>
public sealed class RenameVideo(ChangeableVideos videos, IVideoLibraryStore store) : IUseCase<RenameVideoCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RenameVideoCommand command, CancellationToken cancellationToken)
    {
        var video = await videos.FindAsync(command.VideoId, command.OwnerId, cancellationToken);
        if (!video.IsSuccess) return video.Error;
        if (VideoTitle.Of(command.Title) is not { } title) return VideoErrors.NameInvalid;
        return await store.RenameAsync(command.VideoId, title, cancellationToken) ? Done.Success : VideoErrors.NotFound;
    }
}
