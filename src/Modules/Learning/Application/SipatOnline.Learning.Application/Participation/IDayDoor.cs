using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Participation;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>
/// The way in to the pictures and the videos of a day, for who sees it. What is behind is the same for everyone; the
/// address, and the permission it asks for, is of who opens it.
/// </summary>
public interface IDayDoor
{
    /// <summary>The cover of the training the day is of.</summary>
    string Cover(Guid trackId, DayCover cover);

    /// <summary>One of our videos: as the day has it, and as the library does.</summary>
    VideoFileAddresses Video(Guid lessonId, Guid videoId);
}
