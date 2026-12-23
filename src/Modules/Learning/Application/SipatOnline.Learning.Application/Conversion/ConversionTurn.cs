using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>
/// One turn of the worker: the oldest upload waiting is converted. With none, and at night, the next video online without a
/// 480p goes to the queue: one at a time, so an upload never waits behind them and what is left at 5h waits for the next night.
/// </summary>
public sealed class ConversionTurn(VideoConversionProcessor processor, ConversionQueue queue, TriedTonight tried)
{
    /// <summary>False when there was nothing to do.</summary>
    public async Task<bool> RunAsync(CancellationToken cancellationToken) =>
        await processor.ProcessNextAsync(cancellationToken)
        || await queue.EnqueueOneMissingSd480Async(tried.Videos, cancellationToken);
}
