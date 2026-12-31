using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Observation;
using SipatOnline.Learning.Domain.Participation;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The published days of one company, whoever has them.</summary>
internal sealed class FakeObservedDays(TenantId company) : IObservedDays
{
    public List<DeliveredDay> Days { get; } = [];

    public Task<IReadOnlyList<DeliveredDay>> ListAsync(TenantId tenantId, TrainingFreeze freeze, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DeliveredDay>>(tenantId != company ? []
            : [.. Days.Where(day => !freeze.Applies || day.Training is not { } training || training.EndsAt > freeze.EndedBy)]);

    public async Task<DeliveredDay?> FindAsync(TenantId tenantId, Guid trackId, TrainingFreeze freeze, CancellationToken cancellationToken) =>
        (await ListAsync(tenantId, freeze, cancellationToken)).FirstOrDefault(day => day.TrackId == trackId);
}
