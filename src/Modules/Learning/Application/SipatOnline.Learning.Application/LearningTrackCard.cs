namespace SipatOnline.Learning.Application;

public sealed record LearningTrackCard(
    Guid Id,
    Guid SipatEventId,
    string Title,
    string? Description,
    int RevisionNumber,
    int LessonCount,
    int CompletedLessonCount,
    int ProgressPercentage,
    string? CoverUrl = null,
    string? DayTitle = null,
    int? DayPosition = null,
    int? CoursePosition = null,
    DateOnly? DayDate = null,
    long DurationMilliseconds = 0,
    string? SipatTitle = null,
    DateTimeOffset? SipatStartsAt = null,
    string? SipatStatus = null,
    DateTimeOffset? SipatEndsAt = null,
    // the cover of the training (as its "Conteúdos" card shows it), with its version; null when it has none
    string? SipatCoverUrl = null,
    // the date the day opens on, in a training whose days open each on its own (null: open since it was delivered)
    DateOnly? OpensOn = null,
    // it has not opened yet, as the participant it is closed for is told
    bool IsLocked = false);

public sealed record LearningLessonProgress(
    Guid Id,
    string Title,
    string? Description,
    int Position,
    long DurationMilliseconds,
    long LastPlaybackPositionMilliseconds,
    int WatchedPercentage,
    bool IsCompleted,
    DateTimeOffset? CompletedAt,
    string? SectionTitle = null,
    long WatchedMilliseconds = 0,
    bool IsBonus = false,
    string? Provider = null,
    string? ExternalId = null,
    string? ThumbnailUrl = null);

public sealed record LearningExperience(
    LearningTrackCard Track,
    IReadOnlyList<LearningLessonProgress> Lessons);

/// <summary>
/// One address of the same video; <paramref name="Quality"/> is "1080p", "720p", "480p" or null for a single version.
/// <paramref name="FallbackUrl"/> is the same file through the API, for a network that does not reach the storage the
/// <paramref name="Url"/> points to; null when the <paramref name="Url"/> already is the API.
/// </summary>
public sealed record PlaybackSource(string Url, string? Quality, string? FallbackUrl = null);

public sealed record PlaybackSession(
    string Url,
    string? ContentType,
    DateTimeOffset ExpiresAt,
    Guid SessionId,
    bool IsDevelopmentDemo,
    IReadOnlyList<PlaybackSource>? Sources = null,
    IReadOnlyList<PlaybackCaption>? Captions = null,
    IReadOnlyList<PlaybackAudioTrack>? AudioTracks = null,
    string? SignLanguageUrl = null);

/// <summary>The dubbed sound of the video in one language: one audio file through the API, played in step with the picture.</summary>
public sealed record PlaybackAudioTrack(string Url, string Language, string Label);

/// <summary>The subtitles of the video in one language (WebVTT through the API); <paramref name="Language"/> as "pt-BR".</summary>
public sealed record PlaybackCaption(string Url, string Language, string Label);

public sealed record LearningLessonContext(
    Guid TrackId,
    Guid RevisionId,
    Guid LessonId,
    string ProviderAssetReference,
    long DurationMilliseconds,
    bool IsBonus = false,
    DateOnly? OpensOn = null,
    // when the training of the day ends; null when the day has no training to end
    DateTimeOffset? EndsAt = null);

public sealed record LearningParticipantReport(
    Guid ParticipantId,
    string LoginIdentifier,
    string DisplayName,
    IReadOnlyList<LearningExperience> Tracks);
