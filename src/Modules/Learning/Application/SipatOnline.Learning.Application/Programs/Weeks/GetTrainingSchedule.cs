using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs.Weeks;

/// <summary>When a training can be taken (a template's, or a company's from the operation): the board shows it beside the start.</summary>
public sealed class GetTrainingSchedule(IProgramContents contents) : IUseCase<TrainingScheduleQuery, TrainingSchedule>
{
    public async Task<Result<TrainingSchedule>> HandleAsync(TrainingScheduleQuery command, CancellationToken cancellationToken) =>
        Result<TrainingSchedule>.Success(await contents.ScheduleAsync(command.CourseId, cancellationToken));
}
