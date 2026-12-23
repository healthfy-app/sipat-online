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

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>Converts with ffmpeg in a folder of the machine, one per job.</summary>
public sealed class ConversionBench(
    IVideoSourceStore sources,
    IPlatformCourseVideoStorage storage,
    FfmpegVideoTranscoder transcoder,
    FfmpegProbe probe,
    VideoConversionOptions options,
    ILoggerFactory loggers) : IConversionBench
{
    private readonly ILogger logger = loggers.CreateLogger(ConversionLog.Category);
    private readonly Tools tools = new(sources, storage, transcoder, probe);

    public IConversionWork Open(ClaimedConversionJob job) => new Work(
        tools,
        job.VideoId,
        WorkFolder.Create(
            ConversionWorkspace.JobFolder(options, job.JobId),
            exception => logger.LogWarning(exception, "Could not delete {What} {Id}", "the folder of conversion job", job.JobId)));

    private sealed record Tools(
        IVideoSourceStore Sources, IPlatformCourseVideoStorage Storage, FfmpegVideoTranscoder Transcoder, FfmpegProbe Probe);

    private sealed class Work(Tools tools, Guid videoId, WorkFolder folder) : IConversionWork
    {
        private string? source;

        private string Original => source ?? throw new InvalidOperationException("The original was not brought in.");

        public async Task<bool> BringOriginalAsync(CancellationToken cancellationToken)
        {
            source = await tools.Sources.GetLocalCopyAsync(videoId, folder.Path, cancellationToken);
            return source is not null;
        }

        public Task<int?> OriginalLinesAsync(CancellationToken cancellationToken) => tools.Probe.LinesAsync(Original, cancellationToken);

        public async Task<string?> MakeAsync(VideoRendition rendition, CancellationToken cancellationToken)
        {
            var result = await tools.Transcoder.TranscodeAsync(Original, PathOf(rendition), rendition, cancellationToken);
            if (result.Canceled) throw new OperationCanceledException(cancellationToken);

            return result.Succeeded ? null : result.Error ?? string.Empty;
        }

        public async Task<MadeVideo> InspectAsync(CancellationToken cancellationToken)
        {
            var hd = PathOf(VideoRendition.Hd720);
            // The card's picture: without it the library opens every video just to show a frame of each.
            var picture = Path.Combine(folder.Path, "poster.jpg");
            var taken = await tools.Transcoder.ExtractPosterAsync(hd, picture, cancellationToken)
                ? await File.ReadAllBytesAsync(picture, cancellationToken)
                : null;
            var duration = await tools.Probe.DurationMillisecondsAsync(hd, cancellationToken);
            return new MadeVideo(new FileInfo(hd).Length, duration, taken);
        }

        public Task StoreAsync(VideoRendition rendition, CancellationToken cancellationToken) =>
            tools.Storage.SaveRenditionAsync(videoId, rendition, PathOf(rendition), cancellationToken);

        public void Dispose() => folder.Dispose();

        private string PathOf(VideoRendition rendition) => Path.Combine(
            folder.Path,
            rendition switch
            {
                VideoRendition.Sd480 => "480p.mp4",
                VideoRendition.Fhd1080 => "1080p.mp4",
                _ => "720p.mp4"
            });
    }
}
