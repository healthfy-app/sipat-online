using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>A new training of the company, created as the company's own screen creates one, with its record in the audit.</summary>
public interface INewTrainings
{
    /// <summary>A draft for the whole company, from <paramref name="startsAt"/> to <paramref name="endsAt"/>; its id, or why not.</summary>
    Task<Result<Guid>> CreateForWholeCompanyAsync(string title, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken);
}
