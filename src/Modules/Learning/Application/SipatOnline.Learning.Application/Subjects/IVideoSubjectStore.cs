using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>Which assuntos each video of the library is in.</summary>
public interface IVideoSubjectStore
{
    /// <summary>Every video that is in some assunto, with the ones it is in.</summary>
    Task<IReadOnlyList<VideoSubjects>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Puts the video in these assuntos and in no other.</summary>
    Task SetAsync(VideoSubjects subjects, CancellationToken cancellationToken);

    /// <summary>Puts the videos in some assuntos and takes them out of others. A video that is gone is passed over.</summary>
    Task ChangeAsync(BulkVideoChange change, CancellationToken cancellationToken);
}
