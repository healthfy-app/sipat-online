using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Reports;

public sealed class ListParticipation(ICompanyReach companyReach, LearningActor actor, ILearningStore learningStore)
    : IUseCase<ParticipationQuery, IReadOnlyList<LearningParticipantProgress>>
{
    public async Task<Result<IReadOnlyList<LearningParticipantProgress>>> HandleAsync(
        ParticipationQuery query, CancellationToken cancellationToken)
    {
        var reach = await companyReach.CurrentAsync(cancellationToken);
        if (!reach.Manages)
        {
            return Result<IReadOnlyList<LearningParticipantProgress>>.Failure(LearningErrors.ReportForbidden);
        }

        var company = actor.Company();
        if (!company.IsSuccess)
        {
            return Result<IReadOnlyList<LearningParticipantProgress>>.Failure(company.Error);
        }

        // someone who came from another unit brings their progress; a training that is only of that unit is not shown with it
        var visible = await learningStore.VisibleTrainingsAsync(company.Value, cancellationToken);
        var rows = await learningStore.ListParticipantProgressAsync(company.Value, reach.Narrow(query.Scope), cancellationToken);
        return Result<IReadOnlyList<LearningParticipantProgress>>.Success(
            visible is null ? rows : rows.Where(row => row.SipatEventId is { } training && visible.Contains(training)).ToArray());
    }
}
