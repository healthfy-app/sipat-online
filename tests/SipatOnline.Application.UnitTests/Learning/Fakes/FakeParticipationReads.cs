using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Reports;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The rows of a company, and whom the last reading asked for.</summary>
internal sealed class FakeParticipationReads(params LearningParticipantProgress[] rows) : IParticipationReads
{
    public PeopleScope? Scope { get; private set; }

    public List<LearningTrackSummary> Days { get; } = [];

    public Task<IReadOnlyList<LearningParticipantProgress>> OfCompanyAsync(TenantId tenantId, PeopleScope scope, CancellationToken cancellationToken)
    {
        Scope = scope;
        return Rows(_ => true);
    }

    public Task<IReadOnlyList<LearningParticipantProgress>> OfTrainingAsync(
        TenantId tenantId, Guid sipatEventId, PeopleScope scope, CancellationToken cancellationToken)
    {
        Scope = scope;
        return Rows(row => row.SipatEventId == sipatEventId);
    }

    public Task<IReadOnlyList<LearningParticipantProgress>> OfPersonAsync(TenantId tenantId, Guid participantId, CancellationToken cancellationToken) =>
        Rows(row => row.ParticipantId == participantId);

    public Task<IReadOnlyList<LearningTrackSummary>> DaysAsync(TenantId tenantId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LearningTrackSummary>>(Days);

    private Task<IReadOnlyList<LearningParticipantProgress>> Rows(Func<LearningParticipantProgress, bool> which) =>
        Task.FromResult<IReadOnlyList<LearningParticipantProgress>>(rows.Where(which).ToArray());
}
