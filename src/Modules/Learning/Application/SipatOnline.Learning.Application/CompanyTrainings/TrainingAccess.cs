using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>What whoever asks may do in a training of the company, by its plan and by who the training is for.</summary>
/// <param name="Own">False when it also reaches people who are not theirs: a coordinator sees it and does not change it.</param>
public sealed record TrainingAccess(bool EditDetails, bool EditGrid, bool EditActivities, bool UploadVideo, CompanyPlan Plan, bool Own)
{
    /// <summary>
    /// On Bronze the training is the operation's: the company sees it and does not change it, and the operation does. The
    /// activities and the internal videos follow the plan for both.
    /// </summary>
    public static TrainingAccess Of(CompanyPlan plan, bool operation, bool own)
    {
        var allowed = CompanyCapabilities.For(plan);
        var builds = own && (allowed.CustomizeGrid || operation);
        return new TrainingAccess(builds, builds, own && allowed.Quizzes, own && allowed.InternalVideos, plan, own);
    }

    /// <summary>Why it may not be changed this way, or null.</summary>
    public DomainError? Refuse(TrainingNeed need) => need switch
    {
        TrainingNeed.View => null,
        _ when !Own => CompanyTrainingErrors.NotTheirs,
        TrainingNeed.EditDetails when !EditDetails => PlanRefusal.Of(PlanFeature.Grid),
        TrainingNeed.EditGrid when !EditGrid => PlanRefusal.Of(PlanFeature.Grid),
        TrainingNeed.EditActivities when !EditActivities => PlanRefusal.Of(PlanFeature.Games),
        _ => null
    };
}
