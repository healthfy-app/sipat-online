using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>What the operation changes by hand in the subtitles and dubs, kept together with its line in the audit.</summary>
public sealed class CaptionChanges(CatalogAccess access, AuditedChange changes, CaptionStates states)
{
    /// <summary>A change to one video in one language. Answers how the video is from now on.</summary>
    public async Task<Result<VideoCaptionState>> SaveAsync(
        Guid videoId, string language, string action, Func<CancellationToken, Task> save, CancellationToken cancellationToken)
    {
        await RunAsync(save, access.Line(action, "platform_course_video", videoId) with { Detail = language }, cancellationToken);
        return Result<VideoCaptionState>.Success(await states.OfAsync(videoId, cancellationToken));
    }

    /// <summary>A change to the queue as a whole.</summary>
    /// <param name="detail">What it was about, such as a language; null when the action says it all.</param>
    public Task OfQueueAsync(string action, Func<CancellationToken, Task> save, string? detail, CancellationToken cancellationToken) =>
        RunAsync(save, access.Line(action, "caption_queue", "library") with { Detail = detail }, cancellationToken);

    private Task<Result<Done>> RunAsync(Func<CancellationToken, Task> save, AuditRecord line, CancellationToken cancellationToken) =>
        changes.RunAsync(
            async token =>
            {
                await save(token);
                return Done.Success;
            },
            _ => line,
            cancellationToken);
}
