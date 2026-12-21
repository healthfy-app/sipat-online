namespace SipatOnline.Learning.Application.Dubs;

/// <summary>
/// The dub of a video in one language and the rules of its life in the queue: asked for (again), put at the front, or
/// recorded after a try. An old sound stays playable while a new one is made.
/// </summary>
public sealed class VideoDub(Guid videoId, string language)
{
    private const int MaximumErrorLength = 500;

    public Guid VideoId { get; } = videoId;

    public string Language { get; } = language;

    public string Status { get; set; } = DubStatus.Queued;

    public string? Error { get; set; }

    public int Attempts { get; set; }

    /// <summary>The voice that spoke it.</summary>
    public string? Speaker { get; set; }

    /// <summary>The voice asked for: "female" or "male" (null: the one of every dub so far, a woman's).</summary>
    public string? Voice { get; set; }

    /// <summary>How many characters were spoken: what the voice is billed by.</summary>
    public int Characters { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>When the operation put it at the front of the queue; counts only while not older than <see cref="UpdatedAt"/>.</summary>
    public DateTimeOffset? PrioritizedAt { get; set; }

    /// <summary>There is sound to play (an old one counts while a new one is made).</summary>
    public bool HasAudio => Speaker is not null;

    /// <summary>To the queue (again) in the voice asked for, with every try back.</summary>
    public void Request(string? asked, DateTimeOffset now)
    {
        Status = DubStatus.Queued;
        Voice = DubVoices.VoiceOf(asked);
        Error = null;
        Attempts = 0;
        UpdatedAt = now;
    }

    /// <summary>"Passar na frente". <see cref="UpdatedAt"/> stays: it is still when it was asked.</summary>
    public void PutInFront(DateTimeOffset now) => PrioritizedAt = now;

    /// <summary>
    /// What a try gave. A failed one spends one attempt and keeps the sound it had; a made one keeps the characters
    /// spoken and the voice that spoke them.
    /// </summary>
    public void Record(string status, string? error, int? characters, string? speaker, DateTimeOffset now)
    {
        Status = status;
        Error = error is null ? null : error[..Math.Min(error.Length, MaximumErrorLength)];
        Attempts = status == DubStatus.Failed ? Attempts + 1 : Attempts;
        if (characters is { } spoken)
        {
            Characters = spoken;
            Speaker = speaker;
        }

        UpdatedAt = now;
    }
}
