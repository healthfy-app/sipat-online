namespace SipatOnline.Learning.Contracts;

/// <summary>How far people went in the trainings.</summary>
public interface IPeopleProgress
{
    /// <summary>
    /// The lessons of the published trainings each of these people was given, bonus ones aside. Who was given none is left out.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, LessonTally>> LessonsAsync(Guid companyId, IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken);

    /// <summary>What there is of a person in the trainings of their company, in every one of them.</summary>
    Task<TrainingTally> OfPersonAsync(Guid companyId, Guid personId, CancellationToken cancellationToken);
}
