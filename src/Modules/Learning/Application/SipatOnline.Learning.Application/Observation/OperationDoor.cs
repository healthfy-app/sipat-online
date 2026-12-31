using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Participation;

namespace SipatOnline.Learning.Application.Observation;

/// <summary>The operation's: everything by its own catalog, where it already opens every cover and every video.</summary>
public sealed class OperationDoor : IDayDoor
{
    public static OperationDoor Instance { get; } = new();

    public string Cover(Guid trackId, DayCover cover) => CourseAddresses.Cover(cover.CourseId, cover.ChangedAt);

    public VideoFileAddresses Video(Guid lessonId, Guid videoId) => VideoFileAddresses.OfLibrary(videoId);
}
