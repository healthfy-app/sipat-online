using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Application.Sipats;
using SipatOnline.Sipats.Contracts;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Infrastructure.Adapters;

/// <summary>A new training made by the module's own use case, for the other modules.</summary>
public sealed class TrainingDrafts(IUseCase<SipatEventDataRequest, SipatEvent> create) : ITrainingDrafts
{
    public async Task<Result<Guid>> OpenForWholeCompanyAsync(string title, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken)
    {
        var created = await create.HandleAsync(new SipatEventDataRequest(title, null, startsAt, endsAt, SipatEventAudience.WholeCompany), cancellationToken);
        return created.Map(training => training.Id);
    }
}
