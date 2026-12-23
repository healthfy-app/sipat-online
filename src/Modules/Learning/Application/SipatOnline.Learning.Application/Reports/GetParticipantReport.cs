using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Application.Reach;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Application.Reports;

/// <summary>One person's days, with how far they are in each video, for who manages them.</summary>
public sealed class GetParticipantReport(
    ICompanyReach companyReach, LearningActor actor, IReachedPeople people, IReachedTrainings trainings, IParticipationReads participation, IDeliveredDays days)
    : IUseCase<ParticipantReportQuery, LearningParticipantReport>
{
    public async Task<Result<LearningParticipantReport>> HandleAsync(ParticipantReportQuery query, CancellationToken cancellationToken)
    {
        var reach = await companyReach.CurrentAsync(cancellationToken);
        if (!reach.Manages) return LearningErrors.ReportForbidden;

        var company = actor.Company();
        if (!company.IsSuccess) return company.Error;

        var (tenantId, participantId) = (company.Value, query.ParticipantId);
        // who is out of reach is as if they did not exist
        if (!reach.WholeCompany && !await people.ReachesAsync(tenantId.Value, participantId, cancellationToken)) return LearningErrors.ReportedPersonNotFound;

        // only this participant's rows and days, in a fixed number of queries
        var visible = await trainings.VisibleIdsAsync(tenantId.Value, cancellationToken);
        var rows = await participation.OfPersonAsync(tenantId, participantId, cancellationToken);
        var delivered = await days.ListAsync(tenantId, participantId, TrainingFreeze.None, cancellationToken);
        var shown = rows.Where(row => visible is null || (row.SipatEventId is { } training && visible.Contains(training)))
            .Select(row => delivered.FirstOrDefault(day => day.TrackId == row.TrackId))
            .OfType<DeliveredDay>()
            .Select(LearningExperience.Of)
            .ToArray();

        var identity = rows.FirstOrDefault();
        return Result<LearningParticipantReport>.Success(new LearningParticipantReport(
            participantId, identity?.LoginIdentifier ?? string.Empty, identity?.DisplayName ?? string.Empty, shown));
    }
}
