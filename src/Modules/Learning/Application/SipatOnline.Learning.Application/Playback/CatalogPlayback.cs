using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Learning.Application.Playback;

/// <summary>
/// Plays the videos of the library, and the YouTube and Vimeo ones that count. Each playback opens a session
/// (<see cref="PlaybackGrant"/>), and only what fits in it is accepted as watched.
/// </summary>
public sealed class CatalogPlayback(IPlayableVideos videos, PlaybackSources sources, IPlaybackGrants grants, PlaybackOptions options, TimeProvider clock)
    : IVideoPlaybackProvider, IPlaybackEvidenceVerifier
{
    public async Task<Result<PlaybackSession>> CreateSessionAsync(
        string providerAssetReference, Guid participantId, Guid lessonId, CancellationToken cancellationToken)
    {
        if (participantId == Guid.Empty || lessonId == Guid.Empty) return PlaybackErrors.Unavailable;
        if (LessonReference.TryParseExternal(providerAssetReference, out var provider, out var externalId))
        {
            return await ExternalAsync(provider, externalId, participantId, lessonId, cancellationToken);
        }

        if (LessonReference.LibraryVideo(providerAssetReference) is not { } videoId ||
            await videos.FindAsync(videoId, cancellationToken) is not { } video)
        {
            return PlaybackErrors.Unavailable;
        }

        if (!video.IsReady) return PlaybackErrors.NotReady;

        var grant = await OpenAsync(video, participantId, lessonId, cancellationToken);
        var versions = await sources.OfAsync(video, lessonId, cancellationToken);
        var languages = await videos.LanguagesAsync(video.Id, cancellationToken);
        return Result<PlaybackSession>.Success(new PlaybackSession(
            PlaybackSources.Standard(versions), video.ContentType, grant.ExpiresAt, grant.Id, false, versions,
            Captions(lessonId, languages.Subtitles), AudioTracks(lessonId, languages.Dubs, versions.Any(version => version.FallbackUrl is not null)),
            languages.Subtitles.Contains(CaptionLanguages.SignLanguage) ? LessonAddresses.Captions(lessonId, CaptionLanguages.SignLanguage) : null));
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

    /// <summary>
    /// A YouTube or Vimeo video that counts: no file to sign, only the session whose stretches the browser reports from the
    /// provider's player, checked like ours (inside the length, no faster than the clock allows).
    /// </summary>
    private async Task<Result<PlaybackSession>> ExternalAsync(
        VideoProvider provider, string externalId, Guid participantId, Guid lessonId, CancellationToken cancellationToken)
    {
        if (await videos.FindExternalAsync(provider, externalId, cancellationToken) is not { DurationMilliseconds: > 0 } video)
        {
            return PlaybackErrors.Unavailable;
        }

        var grant = await OpenAsync(video, participantId, lessonId, cancellationToken);
        return Result<PlaybackSession>.Success(new PlaybackSession(string.Empty, null, grant.ExpiresAt, grant.Id, false, []));
    }

    private async Task<PlaybackGrant> OpenAsync(PlayableVideo video, Guid participantId, Guid lessonId, CancellationToken cancellationToken)
    {
        var grant = PlaybackGrant.Open(participantId, lessonId, video.Id, video.DurationMilliseconds, clock.GetUtcNow(), options.SessionLifetime);
        await grants.AddAsync(grant, cancellationToken);
        return grant;
    }

    /// <summary>The subtitles in the order of the player's menu: Portuguese first. Libras is not one of them: it is signed, never read.</summary>
    private static PlaybackCaption[] Captions(Guid lessonId, IEnumerable<string> languages) => languages
        .Where(language => language != CaptionLanguages.SignLanguage)
        .OrderBy(language => language == CaptionLanguages.Portuguese ? 0 : 1).ThenBy(language => language, StringComparer.Ordinal)
        .Select(language => new PlaybackCaption(LessonAddresses.Captions(lessonId, language), language, CaptionWords.NameOf(language)))
        .ToArray();

    /// <param name="fromStorage">The files come from a storage by link, and some networks do not reach it.</param>
    private static PlaybackAudioTrack[] AudioTracks(Guid lessonId, IEnumerable<string> languages, bool fromStorage) => languages
        .Where(language => DubLanguages.RenditionOf(language) is not null)
        .Select(language => new PlaybackAudioTrack(
            LessonAddresses.Audio(lessonId, language), language, CaptionWords.NameOf(language),
            fromStorage ? LessonAddresses.Audio(lessonId, language, viaServer: true) : null))
        .ToArray();
}
