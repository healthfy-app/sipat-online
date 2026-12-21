using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Reports;

public sealed class GetParticipantReport(ICompanyReach companyReach, LearningActor actor, ILearningStore learningStore)
    : IUseCase<ParticipantReportQuery, LearningParticipantReport>
{
    public async Task<Result<LearningParticipantReport>> HandleAsync(ParticipantReportQuery query, CancellationToken cancellationToken)
    {
        var reach = await companyReach.CurrentAsync(cancellationToken);
        if (!reach.Manages)
        {
            return Result<LearningParticipantReport>.Failure(LearningErrors.ReportForbidden);
        }

        var company = actor.Company();
        if (!company.IsSuccess)
        {
            return Result<LearningParticipantReport>.Failure(company.Error);
        }

        var tenantId = company.Value;
        var participantId = query.ParticipantId;
        // who is out of reach is as if they did not exist
        if (!reach.WholeCompany && (await learningStore.PlaceOfAsync(tenantId, participantId, cancellationToken) is not { } place || !reach.Covers(place.UnitId)))
        {
            return Result<LearningParticipantReport>.Failure(LearningErrors.ReportedPersonNotFound);
        }

        // only this participant's rows and tracks, in a fixed number of queries
        var visible = await learningStore.VisibleTrainingsAsync(tenantId, cancellationToken);
        var rows = await learningStore.ListParticipantProgressAsync(tenantId, participantId, cancellationToken);
        var experiences = await learningStore.ListAssignedExperiencesAsync(tenantId, participantId, BuildingBlocks.Application.Plans.TrainingFreeze.None, cancellationToken);
        var tracks = new List<LearningExperience>();
        foreach (var row in rows.Where(row => visible is null || (row.SipatEventId is { } training && visible.Contains(training))))
        {
            var experience = experiences.FirstOrDefault(item => item.Track.Id == row.TrackId);
            if (experience is not null)
            {
                tracks.Add(experience);
            }
        }

        var identity = rows.FirstOrDefault();
        return Result<LearningParticipantReport>.Success(new LearningParticipantReport(
            participantId, identity?.LoginIdentifier ?? string.Empty, identity?.DisplayName ?? string.Empty, tracks));
    }
}
