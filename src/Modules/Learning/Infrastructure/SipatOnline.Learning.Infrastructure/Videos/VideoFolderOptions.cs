namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>The folder of the videos when they are kept on the machine (the volume of the videos in Docker), section "SipatOnline:PlatformCatalog".</summary>
public sealed class VideoFolderOptions
{
    public const string SectionName = "SipatOnline:PlatformCatalog";

    /// <summary>Empty: a folder beside the program while developing, and nowhere outside it.</summary>
    public string? StoragePath { get; set; }
}
