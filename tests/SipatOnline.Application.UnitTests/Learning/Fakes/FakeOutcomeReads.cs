using SipatOnline.Learning.Application.Reports;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>Someone who finished three games and skipped one, and the trainings the last reading was asked for.</summary>
internal sealed class FakeOutcomeReads : IParticipantOutcomeReads
{
    public static ParticipantOutcomes Outcomes { get; } = new(3, 1, []);

    public IReadOnlySet<Guid>? Trainings { get; private set; }

    public Task<ParticipantOutcomes> ReadAsync(Guid tenantId, Guid participantId, IReadOnlySet<Guid>? trainings, CancellationToken token)
    {
        Trainings = trainings;
        return Task.FromResult(Outcomes);
    }
}
