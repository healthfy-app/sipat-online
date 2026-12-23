using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Participation;

namespace SipatOnline.Learning.Application.Covers;

/// <summary>The cover of a day of the participant: the one the training had when the day was delivered.</summary>
public sealed class GetDayCover(AssignedTracks days, ITrainingCovers covers) : IUseCase<DayCoverQuery, PlatformCourseCover>
{
    public async Task<Result<PlatformCourseCover>> HandleAsync(DayCoverQuery query, CancellationToken cancellationToken)
    {
        var day = await days.FindAsync(query.TrackId, cancellationToken);
        if (!day.IsSuccess) return day.Error;
        return await covers.OfDayAsync(day.Value.Participant.Tenant, query.TrackId, cancellationToken) is { } cover
            ? Result<PlatformCourseCover>.Success(cover)
            : CoverErrors.NotSent;
    }
}
