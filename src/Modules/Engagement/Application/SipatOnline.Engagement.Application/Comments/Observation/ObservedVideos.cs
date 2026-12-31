using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Engagement.Application.Comments.Observation;

/// <summary>
/// The videos the participants of a company have open now, for the operation to look at what they said of each: of a
/// published training, whoever has it. Who looks is nobody there (<see cref="CommentViewer.Observing"/>).
/// </summary>
public sealed class ObservedVideos(CommentAccess access, IOpenVideos videos, IPublishedTrainings trainings)
{
    public async Task<Result<(CommentViewer Observer, CommentPlace Place)>> FindAsync(Guid trackId, Guid lessonId, CancellationToken cancellationToken)
    {
        var found = await access.ObserverAsync(cancellationToken);
        if (!found.IsSuccess) return Result<(CommentViewer, CommentPlace)>.Failure(found.Error);
        return await videos.FindAsync(trackId, lessonId, cancellationToken) is { } place &&
            (await trainings.OfAsync([found.Value.Tenant], cancellationToken)).Any(training => training.Id == place.Training)
                ? Result<(CommentViewer, CommentPlace)>.Success((found.Value, place))
                : Result<(CommentViewer, CommentPlace)>.Failure(CommentErrors.NoVideo);
    }
}
