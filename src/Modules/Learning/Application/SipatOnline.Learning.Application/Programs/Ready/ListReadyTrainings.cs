using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs.Ready;

/// <summary>The trainings of the operation that the company can take ready.</summary>
public sealed class ListReadyTrainings(ReadyCatalog ready) : IUseCase<ReadyTrainingsQuery, IReadOnlyList<ReadyTraining>>
{
    public Task<Result<IReadOnlyList<ReadyTraining>>> HandleAsync(ReadyTrainingsQuery command, CancellationToken cancellationToken) =>
        ready.ListAsync(cancellationToken);
}
