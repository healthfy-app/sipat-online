using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Application.Reports;

/// <summary>How far each person went in each training of the company, among the people and the trainings whoever asks can reach.</summary>
public sealed class ListParticipation(ICompanyReach companyReach, LearningActor actor, IReachedTrainings trainings, IParticipationReads participation)
    : IUseCase<ParticipationQuery, IReadOnlyList<LearningParticipantProgress>>
{
    public async Task<Result<IReadOnlyList<LearningParticipantProgress>>> HandleAsync(ParticipationQuery query, CancellationToken cancellationToken)
    {
        var reach = await companyReach.CurrentAsync(cancellationToken);
        if (!reach.Manages) return LearningErrors.ReportForbidden;

        var company = actor.Company();
        if (!company.IsSuccess) return company.Error;

        // someone who came from another unit brings their progress; a training that is only of that unit is not shown with it
        var visible = await trainings.VisibleIdsAsync(company.Value.Value, cancellationToken);
        var rows = await participation.OfCompanyAsync(company.Value, reach.Narrow(query.Scope), cancellationToken);
        return Result<IReadOnlyList<LearningParticipantProgress>>.Success(
            visible is null ? rows : rows.Where(row => row.SipatEventId is { } training && visible.Contains(training)).ToArray());
    }
}
