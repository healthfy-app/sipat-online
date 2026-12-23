using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Infrastructure.Catalog;

/// <summary>The name of the company's training follows its content's, written at once in the transaction open.</summary>
public sealed class CourseTrainingTitles(ITrainingRecords records) : ICourseTrainingTitles
{
    public Task FollowAsync(Guid courseId, string title, CancellationToken cancellationToken) =>
        records.RenameAsync(courseId, title, cancellationToken);
}
