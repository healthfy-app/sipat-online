using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Application.Playback;

/// <summary>
/// Plays a video for a participant. Each playback opens a session (<see cref="PlaybackGrant"/>), of our own videos and of the
/// YouTube and Vimeo ones that count, and only what fits in it is accepted as watched: inside the length, no faster than the
/// clock allows.
/// </summary>
public sealed class ParticipantPlayback(IVideoMediaProvider videos, IPlaybackGrants grants, PlaybackOptions options, TimeProvider clock)
    : IVideoPlaybackProvider, IPlaybackEvidenceVerifier
{
    public async Task<Result<PlaybackSession>> CreateSessionAsync(
        string providerAssetReference, Guid participantId, Guid lessonId, CancellationToken cancellationToken)
    {
        if (participantId == Guid.Empty || lessonId == Guid.Empty) return PlaybackErrors.Unavailable;
        var found = await videos.FindAsync(lessonId, providerAssetReference, ParticipantDoor.Instance, cancellationToken);
        if (!found.IsSuccess) return found.Error;

        var media = found.Value;
        var grant = PlaybackGrant.Open(participantId, lessonId, media.VideoId, media.DurationMilliseconds, clock.GetUtcNow(), options.SessionLifetime);
        await grants.AddAsync(grant, cancellationToken);
        return Result<PlaybackSession>.Success(PlaybackSession.Of(media, grant));
    }

    public async Task<bool> VerifyRangeAsync(
        Guid sessionId, Guid participantId, Guid lessonId, long startMilliseconds, long endMilliseconds, CancellationToken cancellationToken)
    {
        if (await grants.HoldAsync(sessionId, cancellationToken) is not { } grant ||
            !grant.Accept(participantId, lessonId, startMilliseconds, endMilliseconds, clock.GetUtcNow()))
        {
            return false;
        }

        grants.Save(grant);
        return true;
    }
}
