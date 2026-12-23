using System.Collections.Concurrent;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Infrastructure.Playback;

/// <summary>Plays the public videos of the development trainings, with the sessions kept in memory.</summary>
public sealed class DevelopmentSampleVideoProvider(TimeProvider clock) : IVideoPlaybackProvider, IPlaybackEvidenceVerifier
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(30);
    private readonly ConcurrentDictionary<Guid, PlaybackGrant> grants = new();

    public Task<Result<PlaybackSession>> CreateSessionAsync(
        string providerAssetReference, Guid participantId, Guid lessonId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Sample(providerAssetReference, participantId, lessonId));
    }

    /// <summary>Opens a session for a video whose addresses are already known.</summary>
    public Result<PlaybackSession> Open(
        string url, string contentType, long durationMilliseconds, Guid participantId, Guid lessonId, IReadOnlyList<PlaybackSource> sources)
    {
        var grant = PlaybackGrant.Open(participantId, lessonId, videoId: Guid.Empty, durationMilliseconds, clock.GetUtcNow(), SessionLifetime);
        grants[grant.Id] = grant;
        return Result<PlaybackSession>.Success(new PlaybackSession(url, contentType, grant.ExpiresAt, grant.Id, true, sources));
    }

    public Task<bool> VerifyRangeAsync(
        Guid sessionId, Guid participantId, Guid lessonId, long startMilliseconds, long endMilliseconds, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!grants.TryGetValue(sessionId, out var grant)) return Task.FromResult(false);
        // two stretches of the same session take turns
        lock (grant)
        {
            return Task.FromResult(grant.Accept(participantId, lessonId, startMilliseconds, endMilliseconds, clock.GetUtcNow()));
        }
    }

    private Result<PlaybackSession> Sample(string reference, Guid participantId, Guid lessonId)
    {
        if (participantId == Guid.Empty || lessonId == Guid.Empty) return PlaybackErrors.IdentitiesRequired;
        return SampleVideos.Find(reference) is { } sample
            ? Open(sample.Url, sample.ContentType, sample.DurationMilliseconds, participantId, lessonId, [new PlaybackSource(sample.Url, null)])
            : PlaybackErrors.NotConfigured;
    }
}
