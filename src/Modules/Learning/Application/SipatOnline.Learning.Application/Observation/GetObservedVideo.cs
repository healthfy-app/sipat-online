using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Playback;

namespace SipatOnline.Learning.Application.Observation;

/// <summary>
/// A video of a day of the company's participants, for the operation to play. No session is opened: there is nobody to count
/// what is watched for. An extra is only listed, as for the participants.
/// </summary>
public sealed class GetObservedVideo(ObservedCompany company, IVideoMediaProvider videos) : IUseCase<ObservedVideoQuery, VideoMedia>
{
    public async Task<Result<VideoMedia>> HandleAsync(ObservedVideoQuery query, CancellationToken cancellationToken)
    {
        var found = await company.OpenDayAsync(query.TrackId, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        if (found.Value.Lessons.FirstOrDefault(video => video.Id == query.LessonId) is not { } lesson) return LearningErrors.LessonNotFound;
        return lesson.IsBonus
            ? BonusLessonErrors.Refused
            : await videos.FindAsync(lesson.Id, lesson.Reference, OperationDoor.Instance, cancellationToken);
    }
}
