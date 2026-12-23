using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>One turn of the queue: makes the next thing there is to make, and says how long to rest after it.</summary>
public sealed class CaptionTurn(QueueHead head, CaptionMaking captions, DubMaking dubs, QueuePace pace, QueueHolding holding)
{
    public async Task<TimeSpan> RunAsync(CancellationToken cancellationToken)
    {
        holding.Over();
        try
        {
            var work = await head.NextAsync(cancellationToken);
            if (work is { IsDub: true }) await dubs.MakeAsync(work.Job, cancellationToken);
            else if (work is not null) await captions.MakeAsync(work.Job, cancellationToken);
            return pace.After(work);
        }
        catch (EngineBusyException busy)
        {
            return holding.Until(busy);
        }
    }
}
