using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Participation;

namespace SipatOnline.Learning.Application.Playback;

/// <summary>Finds what a player needs of a video of a day. It only reads: whoever counts what is watched opens a session besides.</summary>
public interface IVideoMediaProvider
{
    /// <param name="reference">What the day has in the place of the video: one of our library, or one of another site.</param>
    /// <param name="door">By where who asks opens the files.</param>
    Task<Result<VideoMedia>> FindAsync(Guid lessonId, string reference, IDayDoor door, CancellationToken cancellationToken);
}
