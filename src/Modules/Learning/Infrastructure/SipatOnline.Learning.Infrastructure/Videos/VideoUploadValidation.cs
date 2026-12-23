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

/// <summary>
/// The checks of every file that passes through the server (type, size, first bytes), done on a temporary copy: nothing goes
/// to the bucket, or takes the name of a video, before the file is known to be a video of the declared size.
/// </summary>
internal static class VideoUploadValidation
{
    /// <summary>The bytes at the start of a file that tell its format.</summary>
    private const int StartLength = 12;

    /// <param name="folder">Where the copy waits: beside its destination when it only has to change its name to get there.</param>
    public static async Task<Result<StagedVideoUpload>> StageAsync(
        Guid videoId, Stream content, string contentType, long declaredSize, string folder, CancellationToken cancellationToken)
    {
        if (!VideoUploadRules.IsVideoContentType(contentType)) return VideoErrors.TypeInvalid;
        if (videoId == Guid.Empty || !VideoUploadRules.IsSizeValid(declaredSize)) return VideoErrors.SizeInvalid;

        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"sipat-upload-{Guid.NewGuid():N}.tmp");
        var accepted = false;
        try
        {
            var (size, start) = await WriteAsync(content, path, cancellationToken);
            if (!VideoUploadRules.IsSizeValid(Math.Max(1, size))) return VideoErrors.TooLong;
            if (size != declaredSize || !VideoUploadRules.HasSignature(start, contentType)) return VideoErrors.ContentInvalid;

            accepted = true;
            return Result<StagedVideoUpload>.Success(new StagedVideoUpload(path, size));
        }
        finally
        {
            if (!accepted) File.Delete(path);
        }
    }

    /// <summary>Writes what comes, up to the first bytes beyond the largest video; the start of the file comes back to be looked at.</summary>
    private static async Task<(long Size, byte[] Start)> WriteAsync(Stream content, string path, CancellationToken cancellationToken)
    {
        await using var target = BigFile.Create(path);
        var buffer = new byte[BigFile.BufferSize];
        var read = await content.ReadAtLeastAsync(buffer, StartLength, throwOnEndOfStream: false, cancellationToken);
        var start = buffer[..Math.Min(read, StartLength)];
        long size = 0;
        while (read > 0 && (size += read) <= VideoUploadRules.MaximumSizeBytes)
        {
            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            read = await content.ReadAsync(buffer, cancellationToken);
        }

        return (size, start);
    }
}
