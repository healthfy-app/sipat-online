using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Subjects;

/// <summary>The list of assuntos the operation keeps, so the same one is not spelled three ways.</summary>
public interface ISubjectStore
{
    /// <summary>The list, by name.</summary>
    Task<IReadOnlyList<VideoSubject>> ListAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The assunto of this name, whatever its case. Nobody else gives a name until the caller's transaction ends:
    /// of two given the same one at the same moment, the second finds the first.
    /// </summary>
    Task<VideoSubject?> HoldNamedAsync(string name, CancellationToken cancellationToken);

    Task<bool> AllExistAsync(IReadOnlyCollection<Guid> subjectIds, CancellationToken cancellationToken);

    Task AddAsync(VideoSubject subject, CancellationToken cancellationToken);

    /// <summary>Takes it off the list and off every video and game it was on. The one that left; null when it was not there.</summary>
    Task<VideoSubject?> DeleteAsync(Guid subjectId, CancellationToken cancellationToken);
}
