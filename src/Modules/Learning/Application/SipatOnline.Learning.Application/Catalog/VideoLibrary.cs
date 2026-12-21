using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using static SipatOnline.Learning.Application.Catalog.CatalogErrors;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The library of videos: what is in it (and still on its way), and taking one out.</summary>
public sealed class VideoLibrary(
    CatalogAccess access,
    IPlatformCourseCatalogStore catalogStore,
    IPlatformCourseVideoStorage videoStorage,
    IApplicationUnitOfWork unitOfWork)
{
    public async Task<Result<IReadOnlyList<PlatformLibraryVideo>>> ListAsync(
        CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess)
        {
            return Result<IReadOnlyList<PlatformLibraryVideo>>.Failure(permission.Error);
        }

        // what another operator is still sending shows up too; past the bucket's window it was given up
        var uploading = await catalogStore.ListUploadingVideosAsync(
            access.Now - CatalogLinkLifetimes.UnfinishedUpload, cancellationToken);
        var library = await catalogStore.ListVideosAsync(cancellationToken);
        return Result<IReadOnlyList<PlatformLibraryVideo>>.Success(
            uploading.Select(video => new PlatformLibraryVideo(video, 0)).Concat(library).ToArray());
    }

    /// <summary>Deletes a video only when no theme, no saved SIPAT and no delivered lesson uses it.</summary>
    public async Task<Result<bool>> DeleteAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var permission = access.Allowed(CatalogPermission.DeleteVideo, videoId);
        if (!permission.IsSuccess)
        {
            return permission;
        }

        var usage = await catalogStore.GetVideoUsageAsync(videoId, cancellationToken);
        if (usage.IsInUse)
        {
            var where = new List<string>();
            if (usage.Themes > 0) where.Add(usage.Themes == 1 ? "1 tema" : $"{usage.Themes} temas");
            if (usage.Programs > 0) where.Add(usage.Programs == 1 ? "1 treinamento pronto" : $"{usage.Programs} treinamentos prontos");
            if (usage.DeliveredLessons > 0) where.Add("treinamentos já entregues a empresas");
            return Failure<bool>(
                "learning.platform_course.video_in_use",
                $"Este vídeo ainda está em uso ({string.Join(", ", where)}). Tire-o de lá antes de excluir.");
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!await catalogStore.DeleteVideoAsync(videoId, cancellationToken))
        {
            return Failure<bool>("learning.platform_course.video_not_found", "O vídeo não foi encontrado.");
        }

        await access.WriteAsync("learning.platform_course.video_deleted", "platform_course_video", videoId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await videoStorage.DeleteAsync(videoId, cancellationToken);
        return Result<bool>.Success(true);
    }
}
