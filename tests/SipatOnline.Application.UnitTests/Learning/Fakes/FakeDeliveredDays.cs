using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Participation;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The days one participant was given, and what was asked of them.</summary>
internal sealed class FakeDeliveredDays(LearningParticipant owner) : IDeliveredDays
{
    public List<DeliveredDay> Days { get; } = [];

    /// <summary>The videos that can be asked for one at a time.</summary>
    public List<LearningLessonContext> Lessons { get; } = [];

    /// <summary>What the last list was told to leave out.</summary>
    public TrainingFreeze? Freeze { get; private set; }

    public Task<IReadOnlyList<DeliveredDay>> ListAsync(TenantId tenantId, Guid participantId, TrainingFreeze freeze, CancellationToken cancellationToken)
    {
        Freeze = freeze;
        return Task.FromResult<IReadOnlyList<DeliveredDay>>(IsOwner(tenantId, participantId)
            ? [.. Days.Where(day => !freeze.Applies || day.Training is not { } training || training.EndsAt > freeze.EndedBy)]
            : []);
    }

    public Task<DeliveredDay?> FindAsync(TenantId tenantId, Guid participantId, Guid trackId, CancellationToken cancellationToken) =>
        Task.FromResult(IsOwner(tenantId, participantId) ? Days.Find(day => day.TrackId == trackId) : null);

    public async Task<DeliveredDayTraining?> FindTrainingAsync(TenantId tenantId, Guid participantId, Guid trackId, CancellationToken cancellationToken) =>
        await FindAsync(tenantId, participantId, trackId, cancellationToken) is { } day ? new(day.SipatEventId, day.Training?.EndsAt) : null;

    public Task<LearningLessonContext?> FindLessonAsync(
        TenantId tenantId, Guid participantId, Guid trackId, Guid lessonId, CancellationToken cancellationToken) =>
        Task.FromResult(IsOwner(tenantId, participantId) ? Lessons.Find(lesson => lesson.TrackId == trackId && lesson.LessonId == lessonId) : null);

    private bool IsOwner(TenantId tenantId, Guid participantId) => owner == new LearningParticipant(participantId, tenantId);
}
