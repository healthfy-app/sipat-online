using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Participation;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Application.Observation;

/// <summary>The days of a company's published trainings as they were delivered, whoever they were given to and with nobody's progress.</summary>
public interface IObservedDays
{
    /// <summary>Every one of them, the latest first; without the ones of a training the freeze leaves out.</summary>
    Task<IReadOnlyList<DeliveredDay>> ListAsync(TenantId tenantId, TrainingFreeze freeze, CancellationToken cancellationToken);

    /// <summary>One of them; null when it would not be in the list.</summary>
    Task<DeliveredDay?> FindAsync(TenantId tenantId, Guid trackId, TrainingFreeze freeze, CancellationToken cancellationToken);
}
