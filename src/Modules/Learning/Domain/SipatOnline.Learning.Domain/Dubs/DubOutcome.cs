namespace SipatOnline.Learning.Domain.Dubs;

/// <summary>What a try of the queue gave: the sound, with who spoke it and how many characters, or the reason there is none.</summary>
public sealed record DubOutcome
{
    private DubOutcome(string? speaker, int characters, string? error) => (Speaker, Characters, Error) = (speaker, characters, error);

    /// <summary>The voices that spoke it; null when the try failed.</summary>
    public string? Speaker { get; }

    public int Characters { get; }

    public string? Error { get; }

    public static DubOutcome Made(string speaker, int characters) => new(speaker, characters, null);

    public static DubOutcome Failed(string error) => new(null, 0, error);
}
