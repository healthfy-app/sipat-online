using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>Deletes a video only when no training of the catalog, no ready training and no delivered lesson uses it.</summary>
public sealed class DeleteVideo(
    CatalogAccess access, IVideoLibraryReads library, IVideoLibraryStore store, IPlatformCourseVideoStorage storage, AuditedChange changes)
    : IUseCase<DeleteVideoCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DeleteVideoCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.DeleteVideo, command.VideoId);
        if (!permission.IsSuccess) return permission.Error;

        return await changes.RunAsync(
            token => TakeOutAsync(command.VideoId, token),
            _ => access.Line("learning.platform_course.video_deleted", "platform_course_video", command.VideoId),
            cancellationToken);
    }

    /// <summary>
    /// Held before its uses are looked at: a training that takes it at this very moment is seen here, or finds it gone. Its file
    /// goes before the commit: when the storage does not answer, the video stays on the list, to be deleted again.
    /// </summary>
    private async Task<Result<Done>> TakeOutAsync(Guid videoId, CancellationToken cancellationToken)
    {
        if (!await store.HoldAsync(videoId, cancellationToken)) return VideoErrors.NotFound;
        var usage = await library.UsageAsync(videoId, cancellationToken);
        if (usage.IsInUse) return VideoErrors.InUse(VideoWords.Places(usage));

        await store.DeleteAsync(videoId, cancellationToken);
        await storage.DeleteAsync(videoId, cancellationToken);
        return Done.Success;
    }
}
