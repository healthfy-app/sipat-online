using Microsoft.Extensions.Configuration;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>Where the videos are kept, section "SipatOnline:VideoStorage": the bucket in R2, or a folder of the machine.</summary>
public sealed class VideoStorageOptions
{
    public const string SectionName = "SipatOnline:VideoStorage";
    public const string ProviderSetting = $"{SectionName}:{nameof(Provider)}";

    /// <summary>"R2" or "File"; empty is the folder.</summary>
    public string Provider { get; set; } = string.Empty;

    public bool InBucket => Is("R2");

    public bool InFolder => string.IsNullOrEmpty(Provider) || Is("File");

    /// <summary>What is configured, or a refusal to start when it is neither place.</summary>
    public static VideoStorageOptions From(IConfiguration configuration)
    {
        var options = configuration.GetSection(SectionName).Get<VideoStorageOptions>() ?? new VideoStorageOptions();
        return options.InBucket || options.InFolder ? options : throw new InvalidOperationException($"Configure {ProviderSetting} como File ou R2.");
    }

    private bool Is(string provider) => string.Equals(Provider, provider, StringComparison.OrdinalIgnoreCase);
}
