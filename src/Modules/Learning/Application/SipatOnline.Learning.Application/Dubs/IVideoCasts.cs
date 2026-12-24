namespace SipatOnline.Learning.Application.Dubs;

/// <summary>Where the people of each video are kept, once they were heard.</summary>
public interface IVideoCasts
{
    /// <summary>The people of a video; null while nobody listened to it.</summary>
    Task<VideoCast?> FindAsync(Guid videoId, CancellationToken cancellationToken);

    /// <summary>Keeps them, in place of what there was.</summary>
    Task KeepAsync(VideoCast cast, CancellationToken cancellationToken);
}
