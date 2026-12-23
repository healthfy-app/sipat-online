namespace SipatOnline.Learning.Application.Playback;

/// <summary>Which videos play, and how long a playback lasts.</summary>
public sealed class PlaybackOptions
{
    public const string SectionName = "SipatOnline:Learning:Playback";
    public const string Catalog = "Catalog";
    public const string Development = "Development";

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
