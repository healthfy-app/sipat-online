using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Gives every ready video its subtitles, one at a time, while the transcription is configured.</summary>
public sealed class VideoCaptionWorker(IServiceScopeFactory scopes, VideoCaptionActivity activity, ILogger<VideoCaptionWorker> logger) : BackgroundService
{
    public static readonly TimeSpan IdleInterval = TimeSpan.FromMinutes(1);
    /// <summary>A pause between two videos: the queue goes slowly on purpose, so the machine never feels it.</summary>
    public static readonly TimeSpan BetweenVideos = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan BetweenTranslations = TimeSpan.FromSeconds(3);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        var caughtUp = false;
        while (!stoppingToken.IsCancellationRequested)
        {
            var wait = IdleInterval;
            // the wait for Workers AI is over: the panel stops saying so (a new "not now" says it again)
            activity.Release();
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                if (!caughtUp)
                {
                    // once, whatever comes of it: a trouble here never holds the subtitles
                    caughtUp = true;
                    var signed = await scope.ServiceProvider.GetRequiredService<SignLanguageCatchUp>().QueueAsync(stoppingToken);
                    if (signed > 0) logger.LogInformation("{Count} captioned videos went to the Libras queue", signed);
                }

                var queue = scope.ServiceProvider.GetRequiredService<CaptionQueue>();
                var pipeline = scope.ServiceProvider.GetRequiredService<VideoCaptionPipeline>();
                var dubs = scope.ServiceProvider.GetRequiredService<DubQueue>();
                var dubbing = scope.ServiceProvider.GetRequiredService<VideoDubPipeline>();
                var paused = await queue.IsPausedAsync(stoppingToken);
                // "Passar na frente": what the operation put at the front goes before the rest, subtitles or dub alike
                var frontCaption = paused ? null : await queue.FrontAsync(stoppingToken);
                var frontDub = paused ? null : await dubs.FrontAsync(stoppingToken);
                if (frontDub is not null && (frontCaption is null || frontDub.At < frontCaption.At))
                {
                    await dubbing.DubAsync(frontDub.Job.VideoId, frontDub.Job.Language, stoppingToken);
                    wait = BetweenVideos;
                }
                else if ((frontCaption?.Job ?? await queue.NextAsync(stoppingToken)) is { } job)
                {
                    if (job.Language == PlatformVideoCaptionEntity.Portuguese)
                    {
                        await pipeline.CaptionAsync(job.VideoId, stoppingToken);
                        wait = BetweenVideos;
                    }
                    else
                    {
                        // a translation is one small request: no need to rest between two of them
                        await pipeline.TranslateAsync(job.VideoId, job.Language, stoppingToken);
                        wait = BetweenTranslations;
                    }
                }
                else if (!paused)
                {
                    // nothing to caption or translate: a dub someone asked for
                    if (await dubs.NextAsync(stoppingToken) is { } dub)
                    {
                        await dubbing.DubAsync(dub.VideoId, dub.Language, stoppingToken);
                        wait = BetweenVideos;
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (WorkersAiLimitException limit)
            {
                // one line for the whole queue, not one per video: everything waits and goes on by itself
                var now = DateTimeOffset.UtcNow;
                wait = limit.ResumeAt > now ? limit.ResumeAt - now : IdleInterval;
                activity.Hold(now + wait, limit.Daily);
                logger.LogWarning(
                    limit.Daily
                        ? "Workers AI: the free allocation of the day is used up; subtitles, translations and dubs wait until {ResumeAt}"
                        : "Workers AI: too many requests; subtitles, translations and dubs wait until {ResumeAt}",
                    limit.ResumeAt);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "The subtitles worker could not read the videos");
            }

            try
            {
                await Task.Delay(wait, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
