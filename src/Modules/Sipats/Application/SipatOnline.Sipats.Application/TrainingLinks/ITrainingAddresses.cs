namespace SipatOnline.Sipats.Application.TrainingLinks;

/// <summary>At whose address each training lives.</summary>
public interface ITrainingAddresses
{
    /// <summary>The key of the training's company, when the training is out for its participants and the company is active.</summary>
    Task<string?> CompanyKeyAsync(Guid sipatEventId, CancellationToken cancellationToken);
}
