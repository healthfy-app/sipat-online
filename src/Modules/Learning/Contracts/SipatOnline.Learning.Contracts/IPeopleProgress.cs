namespace SipatOnline.Learning.Contracts;

/// <summary>How far people went in the trainings.</summary>
public interface IPeopleProgress
{
    /// <summary>What there is of a person in the trainings, in every one of them.</summary>
    Task<TrainingTally> OfPersonAsync(Guid personId, CancellationToken cancellationToken);
}
