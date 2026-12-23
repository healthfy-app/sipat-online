using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Infrastructure.Programs;

/// <summary>A new training, made by the module that keeps the trainings of the companies (<see cref="ITrainingDrafts"/>).</summary>
public sealed class NewTrainingsAdapter(ITrainingDrafts drafts) : INewTrainings
{
    public Task<Result<Guid>> CreateForWholeCompanyAsync(string title, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken) =>
        drafts.OpenForWholeCompanyAsync(title, startsAt, endsAt, cancellationToken);
}
