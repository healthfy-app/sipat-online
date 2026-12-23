using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Contracts;

/// <summary>New trainings, made as the company's own screen makes them: the same checks, and the same record in the audit.</summary>
public interface ITrainingDrafts
{
    /// <summary>A draft for the whole company, from <paramref name="startsAt"/> to <paramref name="endsAt"/>; its id, or why not.</summary>
    Task<Result<Guid>> OpenForWholeCompanyAsync(string title, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken);
}
