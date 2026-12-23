using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>The library of videos: what another operator is still sending first, then what is in it.</summary>
public sealed class ListLibraryVideos(CatalogAccess access, IVideoLibraryReads library, VideoLinkOptions options)
    : IUseCase<ListLibraryVideosQuery, IReadOnlyList<PlatformLibraryVideo>>
{
    public async Task<Result<IReadOnlyList<PlatformLibraryVideo>>> HandleAsync(ListLibraryVideosQuery query, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;

        // past the bucket's window an upload was given up
        var uploading = await library.ListUploadingAsync(access.Now - options.UnfinishedUpload, cancellationToken);
        var videos = await library.ListAsync(cancellationToken);
        return Result<IReadOnlyList<PlatformLibraryVideo>>.Success(
            uploading.Select(video => new PlatformLibraryVideo(video, 0)).Concat(videos).ToArray());
    }
}
