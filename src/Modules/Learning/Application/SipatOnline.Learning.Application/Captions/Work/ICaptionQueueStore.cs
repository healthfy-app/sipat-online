namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>What waits in the subtitles queue, and its one switch.</summary>
public interface ICaptionQueueStore
{
    Task<bool> IsPausedAsync(CancellationToken cancellationToken);

    Task SetPausedAsync(bool paused, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>
    /// The oldest translation waiting (or failed before <paramref name="retryBefore"/> with tries left) whose video has
    /// ready Portuguese subtitles.
    /// </summary>
    Task<CaptionJob?> NextTranslationAsync(DateTimeOffset retryBefore, int maximumAttempts, CancellationToken cancellationToken);

    /// <summary>The video whose Portuguese subtitles were asked for by hand first.</summary>
    Task<Guid?> NextAskedAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The newest ready video of ours without Portuguese subtitles, or whose try failed before
    /// <paramref name="retryBefore"/> with tries left.
    /// </summary>
    Task<Guid?> NextUncaptionedAsync(DateTimeOffset retryBefore, int maximumAttempts, CancellationToken cancellationToken);

    /// <summary>The item put at the front first: Portuguese subtitles, or a translation whose Portuguese is ready.</summary>
    Task<FrontJob?> FrontAsync(CancellationToken cancellationToken);

    /// <summary>Every video with ready Portuguese subtitles and no translation to <paramref name="language"/> (or a failed one).</summary>
    Task<IReadOnlyList<Guid>> WithoutTranslationAsync(string language, CancellationToken cancellationToken);

    /// <summary>
    /// Every video whose Libras was signed word by word (the government's translator was out), not corrected by a
    /// person, and with ready Portuguese subtitles to sign again from.
    /// </summary>
    Task<IReadOnlyList<Guid>> SignedWordByWordAsync(CancellationToken cancellationToken);
}
