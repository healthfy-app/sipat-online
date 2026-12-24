using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Contracts;
using SipatOnline.Learning.Domain.Distribution;

namespace SipatOnline.Learning.Infrastructure.Distribution;

/// <summary>Who arrives in a company, or moves in it, told by the module that keeps the people (<see cref="AssignmentDelivery"/>).</summary>
public sealed class TrainingDelivery(AssignmentDelivery delivery) : ITrainingDelivery
{
    public Task JoinedAsync(Guid companyId, IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken) =>
        delivery.EnsureAssignmentsAsync(companyId, personIds, cancellationToken);

    public async Task<DeliveryChange> MovedAsync(Guid companyId, IReadOnlyCollection<PlaceBefore> people, CancellationToken cancellationToken)
    {
        var sync = await delivery.PlacementChangedAsync(
            companyId, people.Select(person => new PlacementBefore(person.PersonId, person.UnitId, person.SectorId)).ToArray(), cancellationToken);
        return new DeliveryChange(sync.Added, sync.Removed, sync.ReceivedTrainings);
    }
}
