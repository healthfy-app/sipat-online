using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.CompanyTrainings;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>A company's training open in the video editor, with what whoever asks may do in it.</summary>
public sealed class GetCompanyTraining(CompanyTrainingDoor door, ICourseReads courses, BlockedVideos blocked)
    : IUseCase<CompanyTrainingQuery, CompanyTrainingContent>
{
    public async Task<Result<CompanyTrainingContent>> HandleAsync(CompanyTrainingQuery query, CancellationToken cancellationToken)
    {
        var open = await door.EnterAsync(query.CourseId, TrainingNeed.View, cancellationToken);
        if (!open.IsSuccess) return open.Error;
        if (await courses.FindAsync(query.CourseId, cancellationToken) is not { } course) return CatalogErrors.CourseNotFound;

        var kept = await blocked.ListAsync(cancellationToken);
        return Result<CompanyTrainingContent>.Success(
            new CompanyTrainingContent(course, open.Value, [.. course.Videos.Select(video => video.Id).Where(kept.Contains)]));
    }
}
