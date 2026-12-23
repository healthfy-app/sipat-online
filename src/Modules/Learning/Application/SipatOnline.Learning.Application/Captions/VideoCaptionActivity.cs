using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>What this instance is making right now and whether it is waiting, for the progress the library shows.</summary>
public sealed class VideoCaptionActivity
{
    private readonly Lock gate = new();
    private QueueRun? current;
    private QueueHold? held;

    public QueueRun? Current
    {
        get { lock (gate) return current; }
    }

    /// <summary>Set while the engine says "not now".</summary>
    public QueueHold? Held
    {
        get { lock (gate) return held; }
    }

    public void Start(QueueRun run)
    {
        lock (gate) current = run;
    }

    public void Stop(Guid videoId)
    {
        lock (gate)
        {
            if (current?.VideoId == videoId) current = null;
        }
    }

    public void Hold(QueueHold hold)
    {
        lock (gate) held = hold;
    }

    public void Release()
    {
        lock (gate) held = null;
    }
}
