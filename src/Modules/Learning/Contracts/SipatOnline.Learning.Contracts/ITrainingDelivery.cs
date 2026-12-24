namespace SipatOnline.Learning.Contracts;

/// <summary>The live trainings follow the people of a company: who joins it gets theirs, and who changes place has them set right.</summary>
public interface ITrainingDelivery
{
    /// <summary>Gives these people, who just joined, the days of the live trainings that are for them.</summary>
    Task JoinedAsync(Guid companyId, IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken);

    /// <summary>
    /// These people changed unit or sector: they get the live trainings of where they are now, and lose the ones they only
    /// had for being where they were, unless they already started them.
    /// </summary>
    Task<DeliveryChange> MovedAsync(Guid companyId, IReadOnlyCollection<PlaceBefore> people, CancellationToken cancellationToken);
}
