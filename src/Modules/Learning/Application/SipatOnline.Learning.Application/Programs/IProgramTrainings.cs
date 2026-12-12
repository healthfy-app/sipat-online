using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The company's trainings, as the days change them. A training found to change stays tracked until saved.</summary>
public interface IProgramTrainings
{
    /// <summary>The training, when whoever asks sees it; to change it, when it is theirs.</summary>
    Task<Result<ProgramTraining>> FindAsync(Guid tenantId, Guid sipatId, bool changes, CancellationToken cancellationToken);

    Task<Guid> CourseOfAsync(Guid sipatId, CancellationToken cancellationToken);

    void Publish(Guid sipatId);

    void SetPeriod(Guid sipatId, DateTimeOffset startsAt, DateTimeOffset endsAt);

    Task<ProgramUse> UseAsync(Guid sipatId, CancellationToken cancellationToken);

    /// <summary>The training, its content and the days it delivered, with what was done with them (the certificates stay).</summary>
    Task DeleteAsync(ProgramTraining training, CancellationToken cancellationToken);

    /// <summary>Whether one of these games belongs to another company.</summary>
    Task<bool> HasForeignGamesAsync(IReadOnlyCollection<Guid> gameIds, Guid tenantId, CancellationToken cancellationToken);
}
