namespace SipatOnline.Learning.Domain.Captions;

/// <summary>
/// The subtitles of a video in one language and the rules of their life in the queue: asked for, translated again,
/// put at the front, turned off, replaced by a person, or recorded after a try.
/// </summary>
public sealed class VideoCaption(Guid videoId, string language)
{
    /// <summary>What made a file sent by the operation.</summary>
    public const string ManualEngine = "manual";

    private const int MaximumErrorLength = 500;

    public Guid VideoId { get; } = videoId;

    public string Language { get; } = language;

    public string Status { get; private set; } = CaptionStatus.Ready;

    public string? Vtt { get; private set; }

    public string? Error { get; private set; }

    public int Attempts { get; private set; }

    /// <summary>What made a translation: the model's name, or <see cref="ManualEngine"/> for a file sent by the operation.</summary>
    public string? Engine { get; private set; }

    /// <summary>Corrected by a person: the automatic translation leaves it alone unless someone asks for a new one.</summary>
    public bool Revised { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>When the operation put it at the front of the queue; it counts only while not older than <see cref="UpdatedAt"/>.</summary>
    public DateTimeOffset? PrioritizedAt { get; private set; }

    /// <summary>The subtitles as they were kept.</summary>
    public static VideoCaption Kept(Guid videoId, string language, KeptCaption kept) => new(videoId, language)
    {
        Status = kept.Status,
        Vtt = kept.Vtt,
        Error = kept.Error,
        Attempts = kept.Attempts,
        Engine = kept.Engine,
        Revised = kept.Revised,
        UpdatedAt = kept.UpdatedAt,
        PrioritizedAt = kept.PrioritizedAt
    };

    /// <summary>Ready Portuguese subtitles: what the other languages are made from.</summary>
    public bool FeedsTranslations => Language == CaptionLanguages.Portuguese && Status == CaptionStatus.Ready;

    /// <summary>Asked for by hand: to the queue with every try back (what it has stays until the new one).</summary>
    public void Ask(DateTimeOffset now)
    {
        Status = CaptionStatus.Queued;
        Error = null;
        Attempts = 0;
        UpdatedAt = now;
    }

    /// <summary>
    /// The translation to the queue again. Turned off, it stays as it is; corrected by a person, it stays too when
    /// <paramref name="keepRevised"/> (made again by itself, not asked for).
    /// </summary>
    /// <returns>False when it stayed.</returns>
    public bool QueueTranslation(bool keepRevised, DateTimeOffset now)
    {
        if ((keepRevised && Revised) || Status == CaptionStatus.Disabled)
        {
            return false;
        }

        Ask(now);
        Revised = false;
        return true;
    }

    /// <summary>"Passar na frente". <see cref="UpdatedAt"/> stays: it is still when it was asked.</summary>
    public void PutInFront(DateTimeOffset now) => PrioritizedAt = now;

    /// <summary>Off, the player stops showing it (the file stays); on, it shows again.</summary>
    public void SetDisabled(bool disabled, DateTimeOffset now)
    {
        Status = disabled ? CaptionStatus.Disabled : CaptionStatus.Ready;
        UpdatedAt = now;
    }

    /// <summary>A file written or corrected by a person: shown as it is and never replaced by the machine unless asked.</summary>
    public void ReplaceByHand(string vtt, DateTimeOffset now)
    {
        Vtt = vtt;
        Status = Status == CaptionStatus.Disabled ? CaptionStatus.Disabled : CaptionStatus.Ready;
        Error = null;
        Attempts = 0;
        Engine = ManualEngine;
        Revised = true;
        UpdatedAt = now;
    }

    /// <summary>
    /// What a try gave. A failed one keeps the subtitles it had and spends one attempt. Corrected, turned off or asked for
    /// again during the try, the subtitles stay as that left them: it is newer than what the try worked from.
    /// </summary>
    /// <param name="since">Their <see cref="UpdatedAt"/> when the try began.</param>
    /// <returns>False when they stayed.</returns>
    public bool Record(CaptionOutcome outcome, DateTimeOffset since, DateTimeOffset now)
    {
        if (UpdatedAt != since) return false;

        var failed = outcome.Status == CaptionStatus.Failed;
        if (!failed) (Vtt, Engine, Revised) = (outcome.Vtt, outcome.Engine, false);
        Status = outcome.Status;
        Error = outcome.Error is { } error ? error[..Math.Min(error.Length, MaximumErrorLength)] : null;
        Attempts = failed ? Attempts + 1 : Attempts;
        UpdatedAt = now;
        return true;
    }
}
