using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Participation;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>Whoever had their missing days looked for.</summary>
internal sealed class FakeLateDays : ILateDays
{
    public List<LearningParticipant> Given { get; } = [];

    public Task GiveAsync(TenantId tenantId, Guid participantId, CancellationToken cancellationToken)
    {
        Given.Add(new LearningParticipant(participantId, tenantId));
        return Task.CompletedTask;
    }
}
