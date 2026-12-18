using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

public sealed class DeleteProgram(ProgramDeleting deleting) : IUseCase<DeleteProgramCommand, bool>
{
    public Task<Result<bool>> HandleAsync(DeleteProgramCommand command, CancellationToken cancellationToken) =>
        deleting.DeleteAsync(command.SipatId, command.JustCreated, cancellationToken);
}
