using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>
/// One conversion run in its job folder: the original made into the versions of its <see cref="RenditionPlan"/> with
/// ffmpeg, stored, and recorded by <see cref="ConversionResults"/>. Stops writing as soon as the lease is lost.
/// </summary>
public sealed class VideoConversionRun(
    ConversionResults results,
    IPlatformCourseVideoStorage storage,
    IVideoSourceStore sourceStore,
    FfmpegVideoTranscoder transcoder,
    VideoConversionOptions options,
    ILogger<VideoConversionProcessor> logger)
{
    public async Task<ConversionOutcome> ConvertAsync(ClaimedConversionJob job, VideoConversionLease lease, CancellationToken cancellationToken)
    {
        var videoId = job.VideoId;
        if (await results.IsReadyAsync(videoId, cancellationToken) is not { } isReady)
        {
            return ConversionOutcome.Failure(ConversionResults.DeletedBefore);
        }

        var jobFolder = ConversionWorkspace.JobFolder(options, job.JobId);
        Directory.CreateDirectory(jobFolder);
        var source = await sourceStore.GetLocalCopyAsync(videoId, jobFolder, cancellationToken);
        if (source is null)
        {
            return ConversionOutcome.Failure("O arquivo enviado não foi encontrado para a conversão. Envie o vídeo de novo.");
        }

        var plan = isReady
            ? RenditionPlan.ForReadyVideo()
            : RenditionPlan.ForUpload(await transcoder.ProbeHeightAsync(source, cancellationToken));
        foreach (var rendition in plan.Renditions)
        {
            var result = await transcoder.TranscodeAsync(source, OutputPath(job.JobId, rendition), rendition, cancellationToken);
            if (result.Canceled)
            {
                throw new OperationCanceledException(cancellationToken);
            }

            if (!result.Succeeded)
            {
                return ConversionOutcome.Failure($"Não foi possível converter o vídeo: {result.Error}");
            }
        }

        ConvertedVideo? converted = null;
        byte[]? poster = null;
        if (!plan.AddsSd480Only)
        {
            var hd = OutputPath(job.JobId, VideoRendition.Hd720);
            // The card's picture: without it the library opens every video just to show a frame of each.
            var posterPath = Path.Combine(jobFolder, "poster.jpg");
            if (await transcoder.ExtractPosterAsync(hd, posterPath, cancellationToken))
            {
                poster = await File.ReadAllBytesAsync(posterPath, cancellationToken);
            }

            var duration = await transcoder.ProbeDurationMillisecondsAsync(hd, cancellationToken);
            converted = new ConvertedVideo(plan.MakesFhd1080, new FileInfo(hd).Length, duration);
            if (lease.IsLost)
            {
                return ConversionOutcome.Lost;
            }

            await storage.SaveRenditionAsync(videoId, VideoRendition.Hd720, hd, cancellationToken);
        }

        if (lease.IsLost)
        {
            return ConversionOutcome.Lost;
        }

        if (plan.AddsSd480Only)
        {
            await storage.SaveRenditionAsync(videoId, VideoRendition.Sd480, OutputPath(job.JobId, VideoRendition.Sd480), cancellationToken);
        }
        else if (plan.MakesFhd1080)
        {
            await storage.SaveRenditionAsync(videoId, VideoRendition.Fhd1080, OutputPath(job.JobId, VideoRendition.Fhd1080), cancellationToken);
        }

        return await results.RecordAsync(job, plan, converted, poster, cancellationToken) switch
        {
            ConversionEnd.Lost => ConversionOutcome.Lost,
            ConversionEnd.Deleted => ConversionOutcome.Failure(ConversionResults.DeletedDuring),
            _ => ConversionOutcome.Converted(plan)
        };
    }

    /// <summary>The outputs of the run go once it ends, whatever came of it.</summary>
    public void DeleteJobFolder(Guid jobId)
    {
        try
        {
            ConversionWorkspace.DeleteFolder(ConversionWorkspace.JobFolder(options, jobId));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Could not delete {What} {Id}", "the folder of conversion job", jobId);
        }
    }

    private string OutputPath(Guid jobId, VideoRendition rendition) =>
        Path.Combine(
            ConversionWorkspace.JobFolder(options, jobId),
            rendition switch
            {
                VideoRendition.Sd480 => "480p.mp4",
                VideoRendition.Fhd1080 => "1080p.mp4",
                _ => "720p.mp4"
            });
}
