using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Tracks;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The days of one company, their revisions and who was given them.</summary>
internal sealed class FakeTrackStore(TenantId company, List<string> journal) : ITrackStore, ITrackAssignments
{
    public HashSet<Guid> Trainings { get; } = [];

    /// <summary>The active people who take trainings.</summary>
    public HashSet<Guid> People { get; } = [];

    public List<LearningTrack> Tracks { get; } = [];

    public List<LearningTrackRevision> Revisions { get; } = [];

    public List<LearningAssignment> Assignments { get; } = [];

    public Task<bool> TrainingExistsAsync(TenantId tenantId, Guid sipatEventId, CancellationToken cancellationToken) =>
        Task.FromResult(tenantId == company && Trainings.Contains(sipatEventId));

    public void Add(LearningTrack track, LearningTrackRevision initialRevision)
    {
        journal.Add("track");
        Tracks.Add(track);
        Revisions.Add(initialRevision);
    }

    public Task<LearningTrack?> FindAsync(TenantId tenantId, Guid trackId, CancellationToken cancellationToken) =>
        Task.FromResult(Tracks.Find(track => track.TenantId == tenantId && track.Id == trackId));

    public Task<LearningTrackRevision?> FindDraftAsync(TenantId tenantId, Guid trackId, CancellationToken cancellationToken) =>
        Task.FromResult(Revisions.Find(revision => revision.TrackId == trackId && revision.Status == LearningTrackRevisionStatus.Draft));

    public Task<LearningTrackRevision?> FindCurrentAsync(TenantId tenantId, Guid trackId, CancellationToken cancellationToken)
    {
        var track = Tracks.Find(item => item.Id == trackId);
        return Task.FromResult(Revisions.Find(revision => revision.Id == track?.CurrentRevisionId));
    }

    public void AddRevision(LearningTrackRevision revision)
    {
        journal.Add("revision");
        Revisions.Add(revision);
    }

    public Task SaveRevisionAsync(LearningTrack track, LearningTrackRevision revision, CancellationToken cancellationToken)
    {
        journal.Add("save");
        return Task.CompletedTask;
    }

    public Task<bool> IsActiveParticipantAsync(TenantId tenantId, Guid participantId, CancellationToken cancellationToken) =>
        Task.FromResult(tenantId == company && People.Contains(participantId));

    public Task<bool> IsAssignedAsync(TenantId tenantId, Guid participantId, Guid trackId, CancellationToken cancellationToken) =>
        Task.FromResult(Assignments.Exists(item => item.ParticipantId == participantId && item.TrackId == trackId));

    public void Add(LearningAssignment assignment)
    {
        journal.Add("assignment");
        Assignments.Add(assignment);
    }
}
