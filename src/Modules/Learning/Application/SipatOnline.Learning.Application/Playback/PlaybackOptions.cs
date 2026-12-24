namespace SipatOnline.Learning.Application.Playback;

/// <summary>Which videos play, and how long a playback lasts.</summary>
public sealed class PlaybackOptions
{
    public const string SectionName = "SipatOnline:Learning:Playback";
    public const string Catalog = "Catalog";
    public const string Development = "Development";

    /// <summary>What the server says when it refuses to start with what is configured.</summary>
    public const string UnknownProvider = $"Configure {SectionName}:Provider como Development ou Catalog.";

    public const string DevelopmentOnly = $"{SectionName}:Provider=Development só pode ser usado em desenvolvimento.";

    public const string WrongTimes = $"{SectionName}: os tempos precisam ser positivos, e o link dura no máximo 7 dias.";

    /// <summary>The storage signs no link for longer.</summary>
    private static readonly TimeSpan LongestLink = TimeSpan.FromDays(7);

    /// <summary>"Catalog" (the library's videos) or "Development" (public samples, in development only); empty leaves it to the environment.</summary>
    public string? Provider { get; set; }

    /// <summary>How long what is watched counts, since the video was opened.</summary>
    public TimeSpan SessionLifetime { get; set; } = TimeSpan.FromHours(2);

    /// <summary>
    /// How much longer the signed link lasts, so a long pause near the end meets the end of the session instead of a 403
    /// from the storage.
    /// </summary>
    public TimeSpan StorageLinkMargin { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>How long a session that no longer counts is still kept, before it is deleted.</summary>
    public TimeSpan OldSessionsKeptFor { get; set; } = TimeSpan.FromDays(1);

    public TimeSpan LinkLifetime => SessionLifetime + StorageLinkMargin;

    public bool HasTimes =>
        SessionLifetime > TimeSpan.Zero && StorageLinkMargin >= TimeSpan.Zero && LinkLifetime <= LongestLink && OldSessionsKeptFor >= TimeSpan.Zero;

    public bool IsKnown => string.IsNullOrEmpty(Provider) || Is(Catalog) || Is(Development);

    public bool Is(string provider) => string.Equals(Provider, provider, StringComparison.OrdinalIgnoreCase);
}
