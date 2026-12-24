using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>Saves the days of a company's training. It starts on the first and ends on the last, or on its limit date when that one is further ahead.</summary>
public sealed class SaveProgram(ProgramSaving saving) : IUseCase<SaveProgramCommand, IReadOnlyList<ProgramDay>>
{
    public Task<Result<IReadOnlyList<ProgramDay>>> HandleAsync(SaveProgramCommand command, CancellationToken cancellationToken) =>
        saving.SaveAsync(command.SipatId, command.Days, command.EndsOn, command.KeepLimit, command.OpensByDay, cancellationToken);
}
