using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Contracts;

/// <summary>
/// The record of a training of the company (its name, its dates, whether it is out), changed for the module that fills it
/// with days, in the transaction of who asks, who found the training to change already.
/// </summary>
public interface ITrainingRecords
{
    /// <summary>Nobody else changes the training until the transaction ends: what is read of it after this stays so.</summary>
    Task HoldAsync(Guid trainingId, CancellationToken cancellationToken);

    /// <summary>The same, by its content. A content no company's training has (the operation's models) holds nothing.</summary>
    Task HoldByContentAsync(Guid contentId, CancellationToken cancellationToken);

    /// <summary>A draft goes out to the people it is for; one already out stays so. Why not, or null.</summary>
    Task<DomainError?> PublishAsync(Guid trainingId, CancellationToken cancellationToken);

    /// <summary>The training runs as long as its days do. Why not, or null.</summary>
    Task<DomainError?> SetPeriodAsync(Guid trainingId, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken);

    /// <summary>One name: the training whose content is <paramref name="contentId"/> takes the content's, at once.</summary>
    Task RenameAsync(Guid contentId, string title, CancellationToken cancellationToken);

    /// <summary>Takes the training out, at once. What it showed and delivered is gone by then.</summary>
    Task DeleteAsync(Guid trainingId, CancellationToken cancellationToken);
}
