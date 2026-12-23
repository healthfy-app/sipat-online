using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Tracks;

/// <summary>The days of a company and their revisions, as the administrator makes them one by one.</summary>
public interface ITrackStore
{
    /// <summary>Whether the company has this training, and it was not cancelled.</summary>
    Task<bool> TrainingExistsAsync(TenantId tenantId, Guid sipatEventId, CancellationToken cancellationToken);

    /// <summary>A day just made, with its first revision.</summary>
    void Add(LearningTrack track, LearningTrackRevision initialRevision);

    Task<LearningTrack?> FindAsync(TenantId tenantId, Guid trackId, CancellationToken cancellationToken);

    /// <summary>The revision being made, with its videos; null when there is none.</summary>
    Task<LearningTrackRevision?> FindDraftAsync(TenantId tenantId, Guid trackId, CancellationToken cancellationToken);

    /// <summary>The revision people watch, with its videos; null before the first is published.</summary>
    Task<LearningTrackRevision?> FindCurrentAsync(TenantId tenantId, Guid trackId, CancellationToken cancellationToken);

    /// <summary>A revision that goes on from the one people watch.</summary>
    void AddRevision(LearningTrackRevision revision);

    /// <summary>The videos added to a revision and, once it is published, the day that now shows it.</summary>
    Task SaveRevisionAsync(LearningTrack track, LearningTrackRevision revision, CancellationToken cancellationToken);
}
