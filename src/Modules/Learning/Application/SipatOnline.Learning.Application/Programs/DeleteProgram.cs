using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>Deletes a training of the company, with its days and its content. The certificates stay with each person.</summary>
public sealed class DeleteProgram(ProgramDeleting deleting) : IUseCase<DeleteProgramCommand, Done>
{
    public Task<Result<Done>> HandleAsync(DeleteProgramCommand command, CancellationToken cancellationToken) =>
        deleting.DeleteAsync(command.SipatId, command.JustCreated, cancellationToken);
}
