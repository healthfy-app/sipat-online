namespace SipatOnline.Learning.Domain.Dubs;

/// <summary>
/// The dub of a video in one language and the rules of its life in the queue: asked for (again), put at the front, or
/// recorded after a try. An old sound stays playable while a new one is made.
/// </summary>
public sealed class VideoDub(Guid videoId, string language)
{
    private const int MaximumErrorLength = 500;

    public Guid VideoId { get; } = videoId;

    public string Language { get; } = language;

    public string Status { get; private set; } = DubStatus.Queued;

    public string? Error { get; private set; }

    public int Attempts { get; private set; }

    /// <summary>The voices that spoke it, as the engine calls them; null while there is no sound.</summary>
    public string? Speaker { get; private set; }

    /// <summary>What it was asked in, one of <see cref="DubVoices"/> (null: from before there was a choice).</summary>
    public string? Voice { get; private set; }

    /// <summary>How many characters it speaks: what the voices are billed by.</summary>
    public int Characters { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>When the operation put it at the front of the queue; counts only while not older than <see cref="UpdatedAt"/>.</summary>
    public DateTimeOffset? PrioritizedAt { get; private set; }

    /// <summary>The dub as it was kept.</summary>
    public static VideoDub Kept(Guid videoId, string language, KeptDub kept) => new(videoId, language)
    {
        Status = kept.Status,
        Error = kept.Error,
        Attempts = kept.Attempts,
        Speaker = kept.Speaker,
        Voice = kept.Voice,
        Characters = kept.Characters,
        UpdatedAt = kept.UpdatedAt,
        PrioritizedAt = kept.PrioritizedAt
    };

    /// <summary>There is sound to play (an old one counts while a new one is made).</summary>
    public bool HasAudio => Speaker is not null;

    /// <summary>To the queue (again) in what is asked for, with every try back.</summary>
    public void Request(string? asked, DateTimeOffset now)
    {
        Status = DubStatus.Queued;
        Voice = DubVoices.Asked(asked);
        Error = null;
        Attempts = 0;
        UpdatedAt = now;
    }

    /// <summary>"Passar na frente". <see cref="UpdatedAt"/> stays: it is still when it was asked.</summary>
    public void PutInFront(DateTimeOffset now) => PrioritizedAt = now;

    /// <summary>
    /// What a try gave. A failed one spends one attempt and keeps the sound there was. Asked for again during the try, the dub
    /// goes on waiting for the newer request, and what was just made plays until then.
    /// </summary>
    public void Record(DubOutcome outcome, AskedDub answered, DateTimeOffset now)
    {
        var made = outcome.Speaker is not null;
        if (made) (Speaker, Characters) = (outcome.Speaker, outcome.Characters);
        if (UpdatedAt != answered.At) return;

        Status = made ? DubStatus.Ready : DubStatus.Failed;
        Error = outcome.Error is { } error ? error[..Math.Min(error.Length, MaximumErrorLength)] : null;
        Attempts = made ? Attempts : Attempts + 1;
        UpdatedAt = now;
    }
}
