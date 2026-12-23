namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>The trainings of a company and their contents, as far as whoever asks reaches.</summary>
public interface ICompanyTrainings
{
    /// <summary>The company's training with this content; null when whoever asks sees none.</summary>
    Task<CompanyTraining?> OfCourseAsync(Guid companyId, Guid courseId, CancellationToken cancellationToken);

    /// <summary>The content of a training of the company; null when it has no such training.</summary>
    Task<Guid?> CourseOfAsync(Guid companyId, Guid sipatId, CancellationToken cancellationToken);

    /// <summary>Whether it is the content of some training, and not a model of the library.</summary>
    Task<bool> IsContentAsync(Guid courseId, CancellationToken cancellationToken);

    /// <summary>Whether the game is in a training of the company that is not whoever asks's to change.</summary>
    Task<bool> HasGameInOthersAsync(Guid companyId, Guid gameId, CancellationToken cancellationToken);
}
