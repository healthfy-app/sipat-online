using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Participation;

namespace SipatOnline.Learning.Application.Covers;

/// <summary>
/// The cover of the training a day belongs to, as the company's "Conteúdos" shows it now (the day's own cover is the one
/// the training had when the day was delivered). Anyone with the day may see it.
/// </summary>
public sealed class GetTrainingCover(AssignedTracks days, ITrainingCovers covers) : IUseCase<TrainingCoverQuery, PlatformCourseCover>
{
    public async Task<Result<PlatformCourseCover>> HandleAsync(TrainingCoverQuery query, CancellationToken cancellationToken)
    {
        var day = await days.FindAsync(query.TrackId, cancellationToken);
        if (!day.IsSuccess) return day.Error;
        return await covers.OfTrainingAsync(day.Value.Participant.Tenant, day.Value.Experience.Track.SipatEventId, cancellationToken) is { } cover
            ? Result<PlatformCourseCover>.Success(cover)
            : CoverErrors.NotSent;
    }
}
