using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>The videos without a 480p the worker already tried tonight (the date in Brasília): each one once a night.</summary>
public sealed class TriedTonight(TimeProvider clock)
{
    private readonly HashSet<Guid> videos = [];
    private DateOnly night;

    public ISet<Guid> Videos
    {
        get
        {
            var today = Brasilia.Today(clock);
            if (night != today)
            {
                night = today;
                videos.Clear();
            }

            return videos;
        }
    }
}
