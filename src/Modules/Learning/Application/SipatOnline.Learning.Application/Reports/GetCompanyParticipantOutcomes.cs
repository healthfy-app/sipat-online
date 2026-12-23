using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Application.Reports;

/// <summary>The outcomes of a person of any company, for the operation: of every training.</summary>
public sealed class GetCompanyParticipantOutcomes(CompanyLearningAccess companies, IReachedPeople people, IParticipantOutcomeReads outcomes)
    : IUseCase<CompanyParticipantOutcomesQuery, ParticipantOutcomes>
{
    public async Task<Result<ParticipantOutcomes>> HandleAsync(CompanyParticipantOutcomesQuery query, CancellationToken cancellationToken)
    {
        if (await companies.RefuseAsync(query.CompanyId, cancellationToken) is { } refused) return refused;
        if (!await people.ReachesAsync(query.CompanyId, query.ParticipantId, cancellationToken)) return LearningErrors.ReportedPersonNotFound;
        return Result<ParticipantOutcomes>.Success(await outcomes.ReadAsync(query.CompanyId, query.ParticipantId, null, cancellationToken));
    }
}
