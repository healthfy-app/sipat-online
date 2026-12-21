namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The games in the middle of the videos of a company's training, and the ones the operation's models have.</summary>
public interface ITrainingCheckpointModels
{
    /// <summary>The videos the training has now.</summary>
    Task<IReadOnlyList<Guid>> VideosOfAsync(Guid courseId, CancellationToken cancellationToken);

    /// <summary>Gives the videos just added to the training the stops they have in the models, to be saved with the change.</summary>
    Task BringFromModelsAsync(Guid courseId, IReadOnlyCollection<Guid> addedVideoIds, CancellationToken cancellationToken);
}
