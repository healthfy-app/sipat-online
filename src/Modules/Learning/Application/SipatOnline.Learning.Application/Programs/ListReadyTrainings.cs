using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

public sealed class ListReadyTrainings(ReadyCatalog ready) : IUseCase<ReadyTrainingsQuery, IReadOnlyList<ReadyTraining>>
{
    public Task<Result<IReadOnlyList<ReadyTraining>>> HandleAsync(ReadyTrainingsQuery command, CancellationToken cancellationToken) =>
        ready.ListAsync(cancellationToken);
}
