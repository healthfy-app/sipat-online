namespace SipatOnline.Sipats.Contracts;

/// <summary>The trainings that are out, for whoever takes care of more than one company.</summary>
public interface IPublishedTrainings
{
    /// <summary>Those of these companies and of no other, the ones that start last first.</summary>
    Task<IReadOnlyList<PublishedTraining>> OfAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken);
}
