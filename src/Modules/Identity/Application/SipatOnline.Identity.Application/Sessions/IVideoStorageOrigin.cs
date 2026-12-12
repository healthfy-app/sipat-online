namespace SipatOnline.Identity.Application.Sessions;

/// <summary>
/// Scheme and host of the storage the video links point to, or null when the API serves the files itself. The session
/// answers with it, so the app checks that the viewer's network reaches the storage long before a video is opened.
/// </summary>
public interface IVideoStorageOrigin
{
    string? Origin { get; }
}
