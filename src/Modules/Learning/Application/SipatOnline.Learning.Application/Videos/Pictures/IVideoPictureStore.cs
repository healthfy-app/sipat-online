namespace SipatOnline.Learning.Application.Videos.Pictures;

/// <summary>The picture of each video: the one chosen in the library, or the frame taken when it was converted.</summary>
public interface IVideoPictureStore
{
    /// <summary>Null when the video has none.</summary>
    Task<VideoPicture?> FindAsync(Guid videoId, CancellationToken cancellationToken);

    Task SetAsync(Guid videoId, VideoPicture picture, DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>The card goes back to showing a frame of the video itself.</summary>
    Task RemoveAsync(Guid videoId, CancellationToken cancellationToken);
}
