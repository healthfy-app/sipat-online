using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Quality;

/// <summary>The sums of a group of sessions, in the shape the query writes them.</summary>
internal sealed class SessionTotals
{
    public int Sessions { get; set; }

    public int NeverStarted { get; set; }

    public int StalledSessions { get; set; }

    public long StallMilliseconds { get; set; }

    public long WatchedMilliseconds { get; set; }

    public double? AverageStartupMilliseconds { get; set; }

    public QualityTotals ToTotals() =>
        new(Sessions, NeverStarted, StalledSessions, StallMilliseconds, WatchedMilliseconds, AverageStartupMilliseconds);
}
