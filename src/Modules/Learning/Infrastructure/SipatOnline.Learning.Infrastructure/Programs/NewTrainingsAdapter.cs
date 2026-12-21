using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Sipats.Application.Sipats;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Programs;

/// <summary>A new training made by the Sipats module's own use case: the same checks, the same audit, the same content.</summary>
public sealed class NewTrainingsAdapter(IUseCase<SipatEventDataRequest, SipatEvent> create) : INewTrainings
{
    public async Task<Result<Guid>> CreateForWholeCompanyAsync(string title, DateTimeOffset startsAt, DateTimeOffset endsAt, CancellationToken cancellationToken)
    {
        var created = await create.HandleAsync(new SipatEventDataRequest(title, null, startsAt, endsAt, SipatEventAudience.WholeCompany), cancellationToken);
        return created.Map(training => training.Id);
    }
}
