namespace SipatOnline.Learning.Application.Catalog;

/// <summary>The name of a company's training, which is its content's: one name, kept in both places.</summary>
public interface ICourseTrainingTitles
{
    /// <summary>The trainings whose content is <paramref name="courseId"/> take <paramref name="title"/>, in the same transaction.</summary>
    Task FollowAsync(Guid courseId, string title, CancellationToken cancellationToken);
}
