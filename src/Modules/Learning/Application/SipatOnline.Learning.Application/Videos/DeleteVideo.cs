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
        var usage = await library.UsageAsync(command.VideoId, cancellationToken);
        if (usage.IsInUse) return VideoErrors.InUse(usage.InWords());

        var deleted = await changes.RunAsync(
            async token => await store.DeleteAsync(command.VideoId, token) ? Done.Success : VideoErrors.NotFound,
            _ => access.Line("learning.platform_course.video_deleted", "platform_course_video", command.VideoId),
            cancellationToken);
        if (deleted.IsSuccess) await storage.DeleteAsync(command.VideoId, cancellationToken);
        return deleted;
    }
}
