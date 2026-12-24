using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>The changes to the library of videos.</summary>
public interface IVideoLibraryStore
{
    /// <summary>The video in the library. One that belongs to a company is private to it from the save that creates it.</summary>
    Task AddAsync(PlatformCourseVideo video, CancellationToken cancellationToken);

    /// <summary>
    /// A YouTube or Vimeo video. A link is unique on the whole platform: when another request, or another company,
    /// registered it first, theirs comes back.
    /// </summary>
    Task<PlatformCourseVideo> AddExternalAsync(PlatformCourseVideo video, CancellationToken cancellationToken);

    /// <summary>False when there is no such video.</summary>
    Task<bool> RenameAsync(Guid videoId, string title, CancellationToken cancellationToken);

    /// <summary>Holds a video until the transaction ends: nobody changes it, or puts it in a training, meanwhile. False when there is no such video.</summary>
    Task<bool> HoldAsync(Guid videoId, CancellationToken cancellationToken);

    /// <summary>Removes a video (and its checkpoints). False when there is no such video.</summary>
    Task<bool> DeleteAsync(Guid videoId, CancellationToken cancellationToken);

    /// <summary>Removes a video only while it is still being sent. False when there is no such video.</summary>
    Task<bool> DeleteUploadingAsync(Guid videoId, CancellationToken cancellationToken);
}
