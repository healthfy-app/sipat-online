using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.SipatPrograms;

/// <summary>Deletes a ready program. The companies that already received it keep theirs.</summary>
public sealed class DeleteSipatProgram(CatalogAccess access, ISipatProgramStore programs, AuditedChange changes) : IUseCase<DeleteSipatProgramCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DeleteSipatProgramCommand command, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission.Error;
        return await changes.RunAsync(
            async token => await programs.DeleteAsync(command.ProgramId, token) ? Done.Success : SipatProgramErrors.NotFound,
            _ => access.Line("learning.program.deleted", "sipat_program", command.ProgramId),
            cancellationToken);
    }
}
