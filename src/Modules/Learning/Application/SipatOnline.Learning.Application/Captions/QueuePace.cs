using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>How long the queue rests between one thing and the next: it goes slowly on purpose, so the machine never feels it.</summary>
public sealed record QueuePace(TimeSpan Idle, TimeSpan BetweenVideos, TimeSpan BetweenTranslations)
{
    /// <summary>The rest after making <paramref name="work"/>; null: there was nothing to make.</summary>
    public TimeSpan After(QueuedWork? work) => work switch
    {
        null => Idle,
        { IsLight: true } => BetweenTranslations,
        _ => BetweenVideos
    };
}
