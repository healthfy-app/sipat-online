using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The company's trainings, as the days change them.</summary>
public interface IProgramTrainings
{
    /// <summary>The training, when whoever asks sees it; to change it, when it is theirs.</summary>
    Task<Result<ProgramTraining>> FindAsync(Guid tenantId, Guid sipatId, bool changes, CancellationToken cancellationToken);

    Task<Guid> CourseOfAsync(Guid sipatId, CancellationToken cancellationToken);

    /// <summary>Nobody else changes the training, nor its days, until the caller's transaction ends.</summary>
    Task HoldAsync(Guid sipatId, CancellationToken cancellationToken);

    /// <summary>Publishes the training, with the commit of the caller's transaction. Why not, or null.</summary>
    Task<DomainError?> PublishAsync(Guid sipatId, CancellationToken cancellationToken);

    /// <summary>Gives the training these dates, with the commit of the caller's transaction. Why not, or null.</summary>
    Task<DomainError?> SetPeriodAsync(Guid sipatId, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken);

    Task<ProgramUse> UseAsync(Guid sipatId, CancellationToken cancellationToken);

    /// <summary>The training, its content and the days it delivered, with what was done with them (the certificates stay).</summary>
    Task DeleteAsync(ProgramTraining training, CancellationToken cancellationToken);

    /// <summary>Whether one of these games belongs to another company.</summary>
    Task<bool> HasForeignGamesAsync(IReadOnlyCollection<Guid> gameIds, Guid tenantId, CancellationToken cancellationToken);
}
