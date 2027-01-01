using SipatOnline.Learning.Application.Reports;
using SipatOnline.Learning.Domain.Activities;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>Someone who finished two games and skipped one, and the trainings the last reading was asked for.</summary>
internal sealed class FakeOutcomeReads : IParticipantOutcomeReads
{
    public static ParticipantOutcomes Outcomes { get; } = new([Played(ActivityOutcomes.Completed), Played(ActivityOutcomes.Skipped), Played(ActivityOutcomes.Completed)], []);

    private static OutcomeGame Played(string outcome) => new(Guid.NewGuid(), "Corta o risco", outcome, 0, 0, DateTimeOffset.UnixEpoch);

    public IReadOnlySet<Guid>? Trainings { get; private set; }

    public Task<ParticipantOutcomes> ReadAsync(Guid tenantId, Guid participantId, IReadOnlySet<Guid>? trainings, CancellationToken token)
    {
        Trainings = trainings;
        return Task.FromResult(Outcomes);
    }
}
