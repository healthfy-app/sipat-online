using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Progress;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application;

/// <summary>Where someone is: their unit, or none.</summary>
public sealed record PersonPlace(Guid? UnitId);

public interface ILearningStore
{
    Task<bool> SipatBelongsToTenantAsync(
        TenantId tenantId,
        Guid sipatEventId,
        CancellationToken cancellationToken);

    Task<bool> IsActiveParticipantAsync(
        TenantId tenantId,
        Guid participantId,
        CancellationToken cancellationToken);

    Task CreateTrackAsync(
        LearningTrack track,
        LearningTrackRevision initialRevision,
        CancellationToken cancellationToken);

    Task<LearningTrack?> FindTrackAsync(
        TenantId tenantId,
        Guid trackId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<LearningTrackSummary>> ListTenantTracksAsync(
        TenantId tenantId,
        CancellationToken cancellationToken);

    Task<LearningTrackRevision?> FindDraftRevisionAsync(
        TenantId tenantId,
        Guid trackId,
        CancellationToken cancellationToken);

    Task<LearningTrackRevision?> FindCurrentRevisionAsync(
        TenantId tenantId,
        Guid trackId,
        CancellationToken cancellationToken);

    Task SaveRevisionAsync(
        LearningTrack track,
        LearningTrackRevision revision,
        CancellationToken cancellationToken);

    Task AddRevisionAsync(
        LearningTrackRevision revision,
        CancellationToken cancellationToken);

    Task<bool> IsAssignedAsync(
        TenantId tenantId,
        Guid participantId,
        Guid trackId,
        CancellationToken cancellationToken);

    Task AddAssignmentAsync(
        LearningAssignment assignment,
        CancellationToken cancellationToken);

    /// <summary>The days the participant reaches: without the ones of a training the freeze leaves out.</summary>
    Task<IReadOnlyList<LearningTrackCard>> ListAssignedTracksAsync(
        TenantId tenantId,
        Guid participantId,
        TrainingFreeze freeze,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<LearningParticipantProgress>> ListParticipantProgressAsync(
        TenantId tenantId,
        PeopleScope scope,
        CancellationToken cancellationToken);

    /// <summary>The same rows, of one training only: the others are left in the database.</summary>
    Task<IReadOnlyList<LearningParticipantProgress>> ListTrainingProgressAsync(
        TenantId tenantId,
        Guid sipatEventId,
        PeopleScope scope,
        CancellationToken cancellationToken);

    /// <summary>The trainings of the company whoever asks sees; null is every one of them.</summary>
    Task<IReadOnlySet<Guid>?> VisibleTrainingsAsync(TenantId tenantId, CancellationToken cancellationToken);

    /// <summary>The unit of someone of the company; null when they are not of it.</summary>
    Task<PersonPlace?> PlaceOfAsync(TenantId tenantId, Guid participantId, CancellationToken cancellationToken);

    /// <summary>The same rows as <see cref="ListParticipantProgressAsync(TenantId, PeopleScope, CancellationToken)"/>, for one participant only.</summary>
    Task<IReadOnlyList<LearningParticipantProgress>> ListParticipantProgressAsync(
        TenantId tenantId,
        Guid participantId,
        CancellationToken cancellationToken);

    /// <summary>Every track assigned to the participant, with its lessons and progress, newest assignment first; without the ones the freeze leaves out.</summary>
    Task<IReadOnlyList<LearningExperience>> ListAssignedExperiencesAsync(
        TenantId tenantId,
        Guid participantId,
        TrainingFreeze freeze,
        CancellationToken cancellationToken);

    Task<LearningExperience?> GetAssignedExperienceAsync(
        TenantId tenantId,
        Guid participantId,
        Guid trackId,
        CancellationToken cancellationToken);

    Task<LearningLessonContext?> FindAssignedLessonAsync(
        TenantId tenantId,
        Guid participantId,
        Guid trackId,
        Guid lessonId,
        CancellationToken cancellationToken);

    /// <summary>The participant's progress in the lesson. With <paramref name="holdRow"/>, inside a transaction, the row stays
    /// locked until the commit (SELECT ... FOR UPDATE), so a save that reads it next waits for this one.</summary>
    Task<LearningProgress?> FindProgressAsync(
        TenantId tenantId,
        Guid participantId,
        Guid lessonId,
        CancellationToken cancellationToken,
        bool holdRow = false);

    /// <summary>
    /// Creates the progress row right away. False when the participant's progress for this lesson
    /// was created at the same moment by another request (two tabs, a resend): nothing is written.
    /// </summary>
    Task<bool> TryAddProgressAsync(LearningProgress progress, CancellationToken cancellationToken);

    Task SaveProgressAsync(LearningProgress progress, CancellationToken cancellationToken);
}
