using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>A ready training with its days dated in a row from the first one. Nothing is written.</summary>
public sealed class DateReadyTraining(ReadyCatalog ready) : IUseCase<DatedReadyTrainingQuery, ReadyTraining>
{
    public Task<Result<ReadyTraining>> HandleAsync(DatedReadyTrainingQuery command, CancellationToken cancellationToken) =>
        ready.DatedAsync(command.CourseId, command.StartsOn, command.WeekdaysOnly, cancellationToken);
}
