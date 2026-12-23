using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>The videos in a folder of the machine, handed over by the API itself.</summary>
public sealed class FilePlatformCourseVideoStorage(string? configuredStoragePath, bool isDevelopment) : IPlatformCourseVideoStorage
{
    private string? StoragePath => FolderOf(configuredStoragePath, isDevelopment);

    /// <summary>The API serves these files itself: there is no other address for the browser to reach.</summary>
    public Uri? PlaybackOrigin => null;

    /// <summary>The folder the videos are kept in: the configured one, or one beside the program while developing; null when there is none.</summary>
    public static string? FolderOf(string? configured, bool isDevelopment)
    {
        if (!string.IsNullOrWhiteSpace(configured)) return Path.GetFullPath(configured);

        return isDevelopment ? Path.Combine(AppContext.BaseDirectory, "platform-course-videos") : null;
    }

    public async Task<Result<StoredPlatformVideo>> SaveAsync(
        Guid videoId, Stream content, string contentType, long declaredSize, CancellationToken cancellationToken)
    {
        if (StoragePath is not { } folder) return VideoErrors.StorageUnconfigured;

        // it waits beside the videos: giving it its name is then a single step, and no reader finds half a file
        var staged = await VideoUploadValidation.StageAsync(videoId, content, contentType, declaredSize, folder, cancellationToken);
        if (!staged.IsSuccess) return staged.Error;

        using var upload = staged.Value;
        File.Move(upload.Path, PathOf(folder, videoId, VideoRendition.Hd720));
        return Result<StoredPlatformVideo>.Success(new StoredPlatformVideo(contentType, upload.SizeBytes));
    }

    public Task<Stream?> OpenReadAsync(Guid videoId, VideoRendition rendition, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<Stream?>(FindFile(videoId, rendition) is { } path ? BigFile.Open(path) : null);
    }

    public async Task<VideoByteRange?> OpenRangeAsync(
        Guid videoId, VideoRendition rendition, long? from, long? to, CancellationToken cancellationToken)
    {
        var stream = await OpenReadAsync(videoId, rendition, cancellationToken);
        return stream is null ? null : await StretchStream.OfAsync(stream, from, to);
    }

    public Task<Uri?> GetPlaybackUrlAsync(
        Guid videoId, VideoRendition rendition, TimeSpan validFor, CancellationToken cancellationToken) =>
        Task.FromResult<Uri?>(null);

    public async Task SaveRenditionAsync(
        Guid videoId, VideoRendition rendition, string filePath, CancellationToken cancellationToken)
    {
        var folder = StoragePath ?? throw new InvalidOperationException(VideoErrors.StorageUnconfigured.Message);
        Directory.CreateDirectory(folder);
        var destination = PathOf(folder, videoId, rendition);
        // never rewrite the live file in place: a player may be reading byte ranges from it
        var whole = Path.Combine(folder, $"{Guid.NewGuid():N}.tmp");
        try
        {
            await BigFile.CopyAsync(filePath, whole, cancellationToken);
            // Replace swaps in one step, and works while readers hold the old file open
            if (File.Exists(destination)) File.Replace(whole, destination, destinationBackupFileName: null);
            else File.Move(whole, destination);
        }
        finally
        {
            File.Delete(whole);
        }
    }

    public Task DeleteAsync(Guid videoId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        foreach (var rendition in Enum.GetValues<VideoRendition>())
        {
            if (FindFile(videoId, rendition) is { } path) File.Delete(path);
        }

        return Task.CompletedTask;
    }

    /// <summary>The absolute path of a stored version, or null when it is not there.</summary>
    public string? FindFile(Guid videoId, VideoRendition rendition) =>
        StoragePath is { } folder && PathOf(folder, videoId, rendition) is var path && File.Exists(path) ? path : null;

    private static string PathOf(string folder, Guid videoId, VideoRendition rendition) => Path.Combine(
        folder,
        rendition switch
        {
            VideoRendition.Sd480 => $"{videoId:N}.480p.video",
            VideoRendition.Fhd1080 => $"{videoId:N}.1080p.video",
            VideoRendition.DubEs => $"{videoId:N}.es.audio",
            _ => $"{videoId:N}.video"
        });
}
