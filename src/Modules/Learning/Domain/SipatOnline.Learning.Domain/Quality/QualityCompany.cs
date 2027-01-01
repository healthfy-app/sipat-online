namespace SipatOnline.Learning.Domain.Quality;

/// <summary>The company a quality page is about, with its trainings, the latest first.</summary>
public sealed record QualityCompany(Guid Id, string Name, string Key, IReadOnlyList<QualityTraining> Trainings)
{
    /// <summary>The training shown when none is chosen: the latest one that has something to show, or just the latest.</summary>
    public QualityTraining? Shown => Trainings.FirstOrDefault(item => item.HasSessions) ?? Trainings.FirstOrDefault();

    /// <summary>The sessions a page is about: of the training chosen or, without one, of the one shown. Null when the company has no training.</summary>
    public QualityFilter? SessionsOf(Guid? chosen, int? day) => (chosen ?? Shown?.Id) is { } training ? new QualityFilter(Id, training, day) : null;
}
