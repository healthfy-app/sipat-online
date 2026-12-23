using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Contracts;

/// <summary>The groups of a company a training can be for, read and checked as the screen of the audience does.</summary>
public interface ITrainingGroups
{
    /// <summary>
    /// The groups without repeats, without the ones that name nothing, and without a sector of a unit when the whole
    /// unit is already there.
    /// </summary>
    IReadOnlyList<TrainingGroup> Tidy(IReadOnlyList<TrainingGroup> groups);

    /// <summary>Why these groups cannot be a new training's, or null: too many, or a unit or sector not active in the company.</summary>
    Task<DomainError?> RefuseAsync(Guid companyId, IReadOnlyList<TrainingGroup> groups, CancellationToken cancellationToken);

    /// <summary>The groups of a training of the company, as they are; refused when whoever asks does not see it.</summary>
    Task<Result<IReadOnlyList<TrainingGroup>>> OfTrainingAsync(Guid companyId, Guid trainingId, CancellationToken cancellationToken);
}
