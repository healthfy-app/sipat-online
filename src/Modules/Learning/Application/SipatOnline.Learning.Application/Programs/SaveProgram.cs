using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

public sealed class SaveProgram(ProgramSaving saving) : IUseCase<SaveProgramCommand, IReadOnlyList<ProgramDay>>
{
    public Task<Result<IReadOnlyList<ProgramDay>>> HandleAsync(SaveProgramCommand command, CancellationToken cancellationToken) =>
        saving.SaveAsync(command.SipatId, command.Days, command.EndsOn, command.KeepLimit, command.OpensByDay, cancellationToken);
}
