using SipatOnline.Learning.Application.CompanyTrainings;

namespace SipatOnline.Learning.Endpoints.CompanyTrainings;

/// <summary>What the company of the request may do in one of its trainings, by its plan.</summary>
/// <param name="Own">False when it also reaches others, and whoever asks (a coordinator) only sees it.</param>
public sealed record TrainingAccessResponse(bool EditDetails, bool EditGrid, bool EditActivities, bool UploadVideo, string Plan, bool Own = true)
{
    public static TrainingAccessResponse From(TrainingAccess access) => new(
        access.EditDetails, access.EditGrid, access.EditActivities, access.UploadVideo, access.Plan.ToString(), access.Own);
}
