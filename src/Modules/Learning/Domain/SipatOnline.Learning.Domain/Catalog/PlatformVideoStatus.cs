namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>
/// A video is "Uploading" while the browser still sends it, "Processing" while it is converted; only "Ready" videos can
/// enter a Day.
/// </summary>
public enum PlatformVideoStatus
{
    Ready,
    Processing,
    Failed,
    Uploading
}
