using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>A day of the participant, with its videos; one of a training that ended is refused when the company has a term.</summary>
public sealed class GetAssignedTrack(AssignedTracks days, TimeProvider timeProvider) : IUseCase<AssignedTrackQuery, LearningExperience>
{
    public Task<Result<LearningExperience>> HandleAsync(AssignedTrackQuery query, CancellationToken cancellationToken) =>
        days.FindAsync(query.TrackId, cancellationToken).MapAsync(day => DayTelling.Told(day.Experience, timeProvider));
}
