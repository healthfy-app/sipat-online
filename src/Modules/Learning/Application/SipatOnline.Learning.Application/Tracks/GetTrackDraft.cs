using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Tracks;

public sealed class GetTrackDraft(LearningActor actor, ITrackStore tracks) : IUseCase<TrackDraftQuery, LearningTrackDraft>
{
    public async Task<Result<LearningTrackDraft>> HandleAsync(TrackDraftQuery query, CancellationToken cancellationToken)
    {
        var tenant = actor.Administrator();
        if (!tenant.IsSuccess) return tenant.Error;

        if (await tracks.FindAsync(tenant.Value, query.TrackId, cancellationToken) is not { } track ||
            await tracks.FindDraftAsync(tenant.Value, query.TrackId, cancellationToken) is not { } revision)
        {
            return LearningErrors.DraftNotFound;
        }

        return Result<LearningTrackDraft>.Success(LearningTrackDraft.Of(track, revision));
    }
}
