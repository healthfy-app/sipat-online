using SipatOnline.DevelopmentData.Videos;

namespace SipatOnline.DevelopmentData.Demo;

/// <summary>The one video of the demonstration, which every course of it plays.</summary>
public static class DemoVideo
{
    /// <summary>docker-local.ps1 names the file of the video by this id.</summary>
    public static readonly Guid Id = Guid.Parse("c5000000-0000-4000-8000-000000000001");

    public static string Reference { get; } = PublicSampleVideos.Reference("mdn-flower-demo");
}
