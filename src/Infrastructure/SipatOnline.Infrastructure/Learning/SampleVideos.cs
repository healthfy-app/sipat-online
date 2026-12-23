namespace SipatOnline.Infrastructure.Learning;

/// <summary>The public videos the development trainings play.</summary>
public static class SampleVideos
{
    private static readonly IReadOnlyDictionary<string, SampleVideo> Videos = new Dictionary<string, SampleVideo>(StringComparer.Ordinal)
    {
        ["development:niosh-ergonomic-principles"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/0/08/Practical_Demonstrations_of_Ergonomic_Principles.webm",
            "video/webm",
            443_139),
        ["development:cdc-healthy-snacking"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/b/be/Making_Health_Easier-_Healthy_Snacking_in_Philadelphia%2C_PA.webm",
            "video/webm",
            137_140),
        ["development:niosh-workplace-contaminants"] = new(
            "https://upload.wikimedia.org/wikipedia/commons/7/78/NIOSH_HHE_-_Measuring_Contaminants_on_Workers%E2%80%99_Skin_and_Workplace_Surfaces.webm",
            "video/webm",
            257_953),
        ["development:mdn-flower-demo"] = new(
            "https://interactive-examples.mdn.mozilla.net/media/cc0-videos/flower.mp4",
            "video/mp4",
            5_055)
    };

    /// <summary>The sample a lesson plays; null for any other video.</summary>
    public static SampleVideo? Find(string reference) => Videos.GetValueOrDefault(reference);
}
