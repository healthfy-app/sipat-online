using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>Which assuntos each video of the library is in.</summary>
public interface IVideoSubjectStore
{
    /// <summary>Every video that is in some assunto, with the ones it is in.</summary>
    Task<IReadOnlyList<VideoSubjects>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Those of these videos that are in some assunto, with the ones each is in.</summary>
    Task<IReadOnlyList<VideoSubjects>> OfVideosAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken);

    /// <summary>Puts the videos in some assuntos and takes them out of others, and answers the ones that changed. A video that is gone is passed over.</summary>
    Task<IReadOnlyList<ChangedVideo>> ChangeAsync(BulkVideoChange change, CancellationToken cancellationToken);
}
