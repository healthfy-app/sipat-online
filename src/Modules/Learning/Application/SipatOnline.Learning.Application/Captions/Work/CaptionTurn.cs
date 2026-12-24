using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Application.Captions.Work;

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
