using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Application.Reports;

/// <summary>The outcomes of a person, for who administrates them: only of the trainings they see.</summary>
public sealed class GetParticipantOutcomes(LearningActor actor, IReachedPeople people, IReachedTrainings trainings, IParticipantOutcomeReads outcomes)
    : IUseCase<ParticipantOutcomesQuery, ParticipantOutcomes>
{
    public async Task<Result<ParticipantOutcomes>> HandleAsync(ParticipantOutcomesQuery query, CancellationToken cancellationToken)
    {
        var company = actor.Company();
        if (!company.IsSuccess) return LearningErrors.ReportForbidden;
        var tenantId = company.Value.Value;
        if (!await people.ReachesAsync(tenantId, query.ParticipantId, cancellationToken)) return LearningErrors.ReportedPersonNotFound;
        var visible = await trainings.VisibleIdsAsync(tenantId, cancellationToken);
        return Result<ParticipantOutcomes>.Success(await outcomes.ReadAsync(tenantId, query.ParticipantId, visible, cancellationToken));
    }
}
