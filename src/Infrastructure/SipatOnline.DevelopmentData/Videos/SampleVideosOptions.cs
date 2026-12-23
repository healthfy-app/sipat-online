namespace SipatOnline.DevelopmentData.Videos;

/// <summary>The public videos the development trainings play, each by its name, and how long one stays open.</summary>
public sealed class SampleVideosOptions
{
    public const string SectionName = "SipatOnline:Learning:SampleVideos";

    public Dictionary<string, SampleVideo> Videos { get; } = new(StringComparer.Ordinal)
    {
        ["niosh-ergonomic-principles"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/0/08/Practical_Demonstrations_of_Ergonomic_Principles.webm",
            "video/webm",
            443_139),
        ["cdc-healthy-snacking"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/b/be/Making_Health_Easier-_Healthy_Snacking_in_Philadelphia%2C_PA.webm",
            "video/webm",
            137_140),
        ["niosh-workplace-contaminants"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/7/78/NIOSH_HHE_-_Measuring_Contaminants_on_Workers%E2%80%99_Skin_and_Workplace_Surfaces.webm",
            "video/webm",
            257_953),
        ["mdn-flower-demo"] = new(
            "https://interactive-examples.mdn.mozilla.net/media/cc0-videos/flower.mp4",
            "video/mp4",
            5_055)
    };

    /// <summary>How long what is watched counts, since the video was opened.</summary>
    public TimeSpan SessionLifetime { get; set; } = TimeSpan.FromMinutes(30);

    public bool IsValid => SessionLifetime > TimeSpan.Zero &&
        Videos.Values.All(video => Uri.TryCreate(video.Url, UriKind.Absolute, out _) && video.DurationMilliseconds > 0);
}
