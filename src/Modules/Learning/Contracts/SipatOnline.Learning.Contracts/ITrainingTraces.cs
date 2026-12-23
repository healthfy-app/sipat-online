namespace SipatOnline.Learning.Contracts;

/// <summary>
/// What a module outside keeps about the trainings (what is said and liked under their videos, for one). Learning asks
/// every one of them to erase it when a training is deleted, inside the same transaction.
/// </summary>
public interface ITrainingTraces
{
    Task EraseAsync(Guid companyId, Guid trainingId, CancellationToken cancellationToken);
}
