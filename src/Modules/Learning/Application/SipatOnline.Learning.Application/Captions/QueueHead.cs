using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>What the worker makes next: subtitles, translations and dubs share one queue, one thing at a time.</summary>
public sealed class QueueHead(CaptionQueue captions, DubQueue dubs)
{
    public async Task<QueuedWork?> NextAsync(CancellationToken cancellationToken)
    {
        if (await captions.IsPausedAsync(cancellationToken)) return null;

        // "Passar na frente": what the operation put at the front goes before the rest, subtitles or dub alike
        var caption = await captions.FrontAsync(cancellationToken);
        var dub = await dubs.FrontAsync(cancellationToken);
        if (dub is not null && (caption is null || dub.At < caption.At)) return new QueuedWork(dub.Job, IsDub: true);
        if ((caption?.Job ?? await captions.NextAsync(cancellationToken)) is { } job) return new QueuedWork(job, IsDub: false);

        // nothing to caption or translate: a dub someone asked for
        return await dubs.NextAsync(cancellationToken) is { } asked ? new QueuedWork(asked, IsDub: true) : null;
    }
}
