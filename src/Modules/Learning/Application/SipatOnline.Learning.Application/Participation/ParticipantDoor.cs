using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Participation;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>The participant's: everything by the day, and only while the day is theirs.</summary>
public sealed class ParticipantDoor : IDayDoor
{
    public static ParticipantDoor Instance { get; } = new();

    public string Cover(Guid trackId, DayCover cover) => DayAddresses.TrainingCover(trackId, cover.ChangedAt);

    public VideoFileAddresses Video(Guid lessonId, Guid videoId) => VideoFileAddresses.OfLesson(lessonId);
}
