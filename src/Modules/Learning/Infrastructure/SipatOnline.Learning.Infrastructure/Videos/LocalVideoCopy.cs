using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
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

/// <summary>
/// The copy of the bucket this machine keeps (see <see cref="R2StorageOptions.LocalCopyPath"/>), in the bucket's own layout.
/// The bucket is what counts: what goes wrong here (no room, no permission) is logged and left for the nightly run to put
/// right. A file is written whole under another name and only then given its own, so one found here is never half a file.
/// </summary>
internal sealed class LocalVideoCopy(R2StorageOptions options, ILogger? logger)
{
    private bool IsThere => !string.IsNullOrEmpty(options.LocalCopyPath);

    /// <summary>The API only writes here when told to; otherwise the nightly run alone does.</summary>
    private bool IsKept => IsThere && options.KeepLocalCopy;

    /// <summary>A version of a video, or null when there is no copy or it is not there yet.</summary>
    public FileStream? Open(Guid videoId, VideoRendition rendition)
    {
        if (!IsThere) return null;

        var path = PathOf(videoId, rendition);
        if (!File.Exists(path)) return null;

        try
        {
            // the copy may be replacing or removing this very file: neither is held back by a reader
            return new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete,
                128 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // removed between the look and the opening, or not readable: the storage answers
            return null;
        }
    }

    /// <summary>
    /// Puts a version just stored in the bucket here too, while its file is still on this machine: a new video is in the
    /// copy at once, without waiting for the nightly run.
    /// </summary>
    public async Task KeepAsync(Guid videoId, VideoRendition rendition, string filePath, CancellationToken cancellationToken)
    {
        if (!IsKept) return;

        var destination = PathOf(videoId, rendition);
        string? partial = null;
        try
        {
            var folder = Path.GetDirectoryName(destination)!;
            Directory.CreateDirectory(folder);
            var size = new FileInfo(filePath).Length;
            var free = new DriveInfo(Path.GetFullPath(options.LocalCopyPath)).AvailableFreeSpace;
            if (free - size < options.LocalCopyMinFreeBytes)
            {
                logger?.LogWarning(
                    "Video {VideoId} {Rendition} was not put in the copy on this machine: {Free} bytes free, {Size} to copy, {Margin} to keep",
                    videoId, rendition, free, size, options.LocalCopyMinFreeBytes);
                return;
            }

            partial = Path.Combine(folder, $".{Guid.NewGuid():N}.partial");
            await BigFile.CopyAsync(filePath, partial, cancellationToken);
            File.Move(partial, destination, overwrite: true);
            partial = null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            logger?.LogWarning(exception, "Video {VideoId} {Rendition} was not put in the copy on this machine", videoId, rendition);
        }
        finally
        {
            if (partial is not null)
            {
                try { File.Delete(partial); } catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
            }
        }
    }

    /// <summary>A video removed from the bucket leaves the copy too (the nightly run would remove it anyway).</summary>
    public void Remove(Guid videoId)
    {
        if (!IsKept) return;

        try
        {
            foreach (var rendition in Enum.GetValues<VideoRendition>())
            {
                // a version in a folder of its own (the dubbed audio) may have no folder at all: deleting it would throw
                var file = PathOf(videoId, rendition);
                if (File.Exists(file)) File.Delete(file);
            }

            RemoveIfEmpty(Path.GetDirectoryName(PathOf(videoId, VideoRendition.DubEs))!);
            RemoveIfEmpty(Path.GetDirectoryName(PathOf(videoId, VideoRendition.Hd720))!);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger?.LogWarning(exception, "The copy of video {VideoId} on this machine was not removed", videoId);
        }
    }

    private static void RemoveIfEmpty(string folder)
    {
        if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any()) Directory.Delete(folder);
    }

    private string PathOf(Guid videoId, VideoRendition rendition) => Path.Combine(
        options.LocalCopyPath, R2PlatformCourseVideoStorage.KeyFor(videoId, rendition).Replace('/', Path.DirectorySeparatorChar));
}
