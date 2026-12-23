using SipatOnline.Learning.Application.CompanyTrainings;
using SipatOnline.Learning.Endpoints.Catalog;

namespace SipatOnline.Learning.Endpoints.CompanyTrainings;

/// <param name="UnavailableVideoIds">Videos of the training the company can no longer use (made private to another company, or out of its plan): the editor says so.</param>
public sealed record TrainingEditorResponse(
    PlatformCourseResponse Course,
    TrainingAccessResponse Access,
    Guid SipatId,
    string SipatTitle,
    string SipatStatus,
    IReadOnlyList<Guid> UnavailableVideoIds)
{
    public static TrainingEditorResponse From(CompanyTrainingContent training) => new(
        PlatformCourseResponse.From(training.Course),
        TrainingAccessResponse.From(training.Open.Access),
        training.Open.Training.Id,
        training.Open.Training.Title,
        training.Open.Training.Status,
        training.UnavailableVideoIds);
}
