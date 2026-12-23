using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>One day of a training in the company: made the first time it is delivered, brought to what it has now from then on.</summary>
public sealed class DayPublishing(IDayTracks tracks, TrackCreation creation, DayRefresh refresh)
{
    /// <param name="over">The training has ended.</param>
    public async Task<Result<DeliveredTrack>> PublishAsync(
        Guid tenantId, Guid sipatId, PlatformCourse course, bool over, CancellationToken token)
    {
        if (await tracks.FindAsync(tenantId, sipatId, course.Id, token) is { } trackId)
        {
            var changed = await refresh.RefreshAsync(tenantId, trackId, course, over, token);
            return Result<DeliveredTrack>.Success(new DeliveredTrack(trackId, changed ? DayOutcome.Updated : DayOutcome.Kept));
        }

        return (await creation.CreateAsync(tenantId, sipatId, course, token)).Map(id => new DeliveredTrack(id, DayOutcome.Created));
    }
}
