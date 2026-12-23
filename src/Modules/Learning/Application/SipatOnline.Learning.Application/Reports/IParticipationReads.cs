using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Reports;

/// <summary>
/// How the people of a company are in the days they were given: one row per person and day, with the numbers added up in the
/// database. The extras count in none of them.
/// </summary>
public interface IParticipationReads
{
    Task<IReadOnlyList<LearningParticipantProgress>> OfCompanyAsync(TenantId tenantId, PeopleScope scope, CancellationToken cancellationToken);

    /// <summary>The rows of one training only: the others are left in the database.</summary>
    Task<IReadOnlyList<LearningParticipantProgress>> OfTrainingAsync(
        TenantId tenantId, Guid sipatEventId, PeopleScope scope, CancellationToken cancellationToken);

    /// <summary>The rows of one person only.</summary>
    Task<IReadOnlyList<LearningParticipantProgress>> OfPersonAsync(TenantId tenantId, Guid participantId, CancellationToken cancellationToken);

    /// <summary>Every day of the company, whoever it is for.</summary>
    Task<IReadOnlyList<LearningTrackSummary>> DaysAsync(TenantId tenantId, CancellationToken cancellationToken);
}
