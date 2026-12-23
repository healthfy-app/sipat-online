using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>The engine said "not now": everything in the queue waits, the panel says so, and it goes on by itself.</summary>
public sealed class QueueHolding(VideoCaptionActivity activity, QueuePace pace, ICaptionLog log, TimeProvider clock)
{
    /// <summary>How long the queue waits for the engine.</summary>
    public TimeSpan Until(EngineBusyException busy)
    {
        var now = clock.GetUtcNow();
        var wait = busy.ResumeAt > now ? busy.ResumeAt - now : pace.Idle;
        activity.Hold(new QueueHold(now + wait, busy.Daily));
        log.Held(busy.ResumeAt, busy.Daily);
        return wait;
    }

    /// <summary>The wait is over: the panel stops saying so (a new "not now" says it again).</summary>
    public void Over() => activity.Release();
}
